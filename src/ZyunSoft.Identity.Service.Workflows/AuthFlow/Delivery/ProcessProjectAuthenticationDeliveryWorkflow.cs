using ZyunSoft.Identity.ApiClient.Contracts.Dtos.AuthFlow;
using ZyunSoft.Identity.Service.Features.AuthFlow;
using ZyunSoft.Identity.Service.Features.AuthFlow.Delivery;
using ZyunSoft.Identity.Service.Features.AuthFlow.Steps;
using ZyunSoft.Identity.Service.Features.Project;

using AuthFlowAggregate = ZyunSoft.Identity.Service.Features.AuthFlow.AuthFlow;

namespace ZyunSoft.Identity.Service.Workflows.AuthFlow.Delivery;

/// <summary>Обробляє один захоплений запис outbox доставки auth flow.</summary>
public sealed class ProcessProjectAuthenticationDeliveryWorkflow(
	AuthFlowRepository authFlowRepository,
	AuthFlowDeliveryRepository authFlowDeliveryRepository,
	ProjectRepository projectRepository,
	ProjectAuthenticationDeliveryDispatcher dispatcher)
{
	/// <summary>Виконує доставку, видаляє завершений запис або планує повторну спробу.</summary>
	/// <param name="delivery">Захоплений запис outbox.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Результат обробки.</returns>
	public async Task<ProjectAuthenticationDeliveryProcessingResult> ExecuteAsync(
		AuthFlowDelivery delivery,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(delivery);

		try
		{
			AuthFlowAggregate? flow = await authFlowRepository.FindByIdAsync(delivery.FlowId, cancellationToken);
			if (flow is null || flow.Step is not ProjectConfirmationPendingStep)
			{
				await authFlowDeliveryRepository.DeleteAsync(delivery.FlowId, cancellationToken);
				return ProjectAuthenticationDeliveryProcessingResult.Completed;
			}

			Project project = await projectRepository.GetByIdAsync(delivery.ProjectId, cancellationToken);
			await dispatcher.DispatchAsync(
				project,
				new AuthFlowDeliveryDto(delivery.Id, delivery.FlowId.Value, delivery.AttemptCount),
				cancellationToken);
			await authFlowDeliveryRepository.DeleteAsync(delivery.FlowId, cancellationToken);
			return ProjectAuthenticationDeliveryProcessingResult.Completed;
		}
		catch (Exception exception) when (exception is not OperationCanceledException)
		{
			DateTimeOffset nextAttemptAt = DateTimeOffset.UtcNow.Add(GetRetryDelay(delivery.AttemptCount));
			await authFlowDeliveryRepository.ScheduleRetryAsync(
				delivery.FlowId,
				delivery.AttemptCount,
				nextAttemptAt,
				TruncateError(exception),
				cancellationToken);
			return new ProjectAuthenticationDeliveryProcessingResult(exception);
		}
	}

	private static TimeSpan GetRetryDelay(int attemptCount)
	{
		var seconds = Math.Min(300, Math.Pow(2, Math.Min(attemptCount, 8)));
		return TimeSpan.FromSeconds(seconds);
	}

	private static string TruncateError(Exception exception)
	{
		var error = exception.ToString();
		return error[..Math.Min(error.Length, 4000)];
	}
}

/// <summary>Результат обробки одного outbox-запису.</summary>
public sealed record ProjectAuthenticationDeliveryProcessingResult(Exception? Error)
{
	/// <summary>Успішно або безпечно завершена обробка.</summary>
	public static ProjectAuthenticationDeliveryProcessingResult Completed { get; } = new((Exception?)null);

	/// <summary>Чи потрібно зафіксувати помилку доставки.</summary>
	public bool IsFailed => Error is not null;
}
