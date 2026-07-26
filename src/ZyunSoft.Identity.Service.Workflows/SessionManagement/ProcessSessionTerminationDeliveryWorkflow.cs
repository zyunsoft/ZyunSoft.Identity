using ZyunSoft.Identity.ApiClient.Contracts.Constants;
using ZyunSoft.Identity.ApiClient.Contracts.Dtos.Session;
using ZyunSoft.Identity.Service.Features.Project;
using ZyunSoft.Identity.Service.Features.Project.AuthCompletion.Enums;
using ZyunSoft.Identity.Service.Features.Session.Delivery;
using ZyunSoft.Identity.Service.Workflows.Delivery;
using ZyunSoft.Identity.Service.Workflows.ProjectDelivery;

namespace ZyunSoft.Identity.Service.Workflows.SessionManagement;

/// <summary>Обробляє один outbox-запис завершення сесії.</summary>
public sealed class ProcessSessionTerminationDeliveryWorkflow(
	SessionTerminationDeliveryRepository deliveryRepository,
	ProjectRepository projectRepository,
	ProjectDeliveryDispatcher dispatcher)
{
	/// <summary>Доставляє подію або планує повторну спробу.</summary>
	/// <param name="delivery">Захоплений outbox-запис.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Результат обробки.</returns>
	public async Task<SessionTerminationDeliveryProcessingResult> ExecuteAsync(
		SessionTerminationDelivery delivery,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(delivery);

		try
		{
			Project? project = await projectRepository.FindByIdAsync(delivery.ProjectId, cancellationToken);
			if (project is null || project.Data.AuthCompletion.Type != ProjectAuthCompletionType.MessageBroker)
			{
				await deliveryRepository.DeleteAsync(delivery.SessionId, cancellationToken);
				return SessionTerminationDeliveryProcessingResult.Completed;
			}

			SessionTerminatedDeliveryDto message = new(delivery.Id, delivery.SessionId.Value, delivery.AttemptCount);
			await dispatcher.DispatchAsync(
				project,
				ProjectDeliveryEventTypes.SessionTerminated,
				delivery.Id,
				delivery.AttemptCount,
				message,
				cancellationToken);
			await deliveryRepository.DeleteAsync(delivery.SessionId, cancellationToken);
			return SessionTerminationDeliveryProcessingResult.Completed;
		}
		catch (Exception exception) when (exception is not OperationCanceledException)
		{
			DateTimeOffset nextAttemptAt = DateTimeOffset.UtcNow.Add(DeliveryRetryPolicy.GetDelay(delivery.AttemptCount));
			await deliveryRepository.ScheduleRetryAsync(
				delivery.SessionId,
				delivery.AttemptCount,
				nextAttemptAt,
				DeliveryRetryPolicy.FormatError(exception),
				cancellationToken);
			return new SessionTerminationDeliveryProcessingResult(exception);
		}
	}

}

/// <summary>Результат обробки outbox-запису завершення сесії.</summary>
public sealed record SessionTerminationDeliveryProcessingResult(Exception? Error)
{
	/// <summary>Успішно завершена обробка.</summary>
	public static SessionTerminationDeliveryProcessingResult Completed { get; } = new((Exception?)null);

	/// <summary>Чи завершилась доставка помилкою.</summary>
	public bool IsFailed => Error is not null;
}
