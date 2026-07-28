using ZyunSoft.Identity.ApiClient.Contracts.Constants;
using ZyunSoft.Identity.ApiClient.Contracts.Dtos.AuthFlow;
using ZyunSoft.Identity.Service.Features.AuthFlow;
using ZyunSoft.Identity.Service.Features.AuthFlow.Delivery;
using ZyunSoft.Identity.Service.Features.AuthFlow.Steps;
using ZyunSoft.Identity.Service.Features.Project;
using ZyunSoft.Identity.Service.Workflows.Delivery;
using ZyunSoft.Identity.Service.Workflows.ProjectDelivery;

using AuthFlowAggregate = ZyunSoft.Identity.Service.Features.AuthFlow.AuthFlow;

namespace ZyunSoft.Identity.Service.Workflows.AuthFlow.Delivery;

/// <summary>Обробляє один захоплений запис outbox події життєвого циклу auth flow.</summary>
public sealed class ProcessProjectAuthenticationDeliveryWorkflow(
	AuthFlowRepository authFlowRepository,
	AuthFlowDeliveryRepository authFlowDeliveryRepository,
	ProjectRepository projectRepository,
	ProjectDeliveryDispatcher dispatcher)
{
	/// <summary>Надсилає подію проєкту, видаляє завершений запис або планує повторну спробу.</summary>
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
			if (!string.Equals(delivery.EventType, ProjectDeliveryEventTypes.AuthFlowConfirmed, StringComparison.Ordinal))
			{
				Project lifecycleProject = await projectRepository.GetByIdAsync(delivery.ProjectId, cancellationToken);
				AuthFlowLifecycleDeliveryDto lifecycleMessage = new(
					delivery.Id,
					delivery.FlowId.Value,
					delivery.EventType,
					delivery.State,
					delivery.AttemptCount);
				await dispatcher.DispatchAsync(lifecycleProject, delivery.EventType, delivery.Id, delivery.AttemptCount, lifecycleMessage, cancellationToken);
				await authFlowDeliveryRepository.DeleteAsync(delivery.Id, cancellationToken);
				return ProjectAuthenticationDeliveryProcessingResult.Completed;
			}

			AuthFlowAggregate? flow = await authFlowRepository.FindByIdAsync(delivery.FlowId, cancellationToken);
			if (flow is null
				|| flow.IsIntegrationTest
				|| flow.Step is not ProjectConfirmationPendingStep)
			{
				await authFlowDeliveryRepository.DeleteAsync(delivery.Id, cancellationToken);
				return ProjectAuthenticationDeliveryProcessingResult.Completed;
			}

			Project project = await projectRepository.GetByIdAsync(delivery.ProjectId, cancellationToken);
			AuthFlowDeliveryDto message = new(delivery.Id, delivery.FlowId.Value, flow.State, delivery.AttemptCount);
			await dispatcher.DispatchAsync(
				project,
				ProjectDeliveryEventTypes.AuthFlowConfirmed,
				delivery.Id,
				delivery.AttemptCount,
				message,
				cancellationToken);
			await authFlowDeliveryRepository.DeleteAsync(delivery.Id, cancellationToken);
			return ProjectAuthenticationDeliveryProcessingResult.Completed;
		}
		catch (Exception exception) when (exception is not OperationCanceledException)
		{
			DateTimeOffset nextAttemptAt = DateTimeOffset.UtcNow.Add(DeliveryRetryPolicy.GetDelay(delivery.AttemptCount));
			await authFlowDeliveryRepository.ScheduleRetryAsync(
				delivery.Id,
				delivery.AttemptCount,
				nextAttemptAt,
				DeliveryRetryPolicy.FormatError(exception),
				cancellationToken);
			return new ProjectAuthenticationDeliveryProcessingResult(exception);
		}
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
