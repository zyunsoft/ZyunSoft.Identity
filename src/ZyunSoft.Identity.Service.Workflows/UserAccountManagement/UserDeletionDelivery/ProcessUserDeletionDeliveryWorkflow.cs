using ZyunSoft.Identity.ApiClient.Contracts.Constants;
using ZyunSoft.Identity.ApiClient.Contracts.Dtos.User;
using ZyunSoft.Identity.Service.Features.Project;
using ZyunSoft.Identity.Service.Features.Project.AuthCompletion.Enums;
using ZyunSoft.Identity.Service.Features.User.DeletionDelivery;
using ZyunSoft.Identity.Service.Workflows.Delivery;
using ZyunSoft.Identity.Service.Workflows.ProjectDelivery;

using UserDeletionDeliveryRecord = ZyunSoft.Identity.Service.Features.User.DeletionDelivery.UserDeletionDelivery;

namespace ZyunSoft.Identity.Service.Workflows.UserAccountManagement.UserDeletionDelivery;

/// <summary>Доставляє одну outbox-подію видалення користувача.</summary>
public sealed class ProcessUserDeletionDeliveryWorkflow(
	UserDeletionDeliveryRepository deliveryRepository,
	ProjectRepository projectRepository,
	ProjectDeliveryDispatcher dispatcher)
{
	/// <summary>Доставляє подію або планує повторну спробу.</summary>
	public async Task<UserDeletionDeliveryProcessingResult> ExecuteAsync(UserDeletionDeliveryRecord delivery, CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(delivery);

		try
		{
			Project? project = await projectRepository.FindByIdAsync(delivery.ProjectId, cancellationToken);
			if (project is null || project.Data.AuthCompletion.Type == ProjectAuthCompletionType.Disabled)
			{
				await deliveryRepository.DeleteAsync(delivery.Id, cancellationToken);
				return UserDeletionDeliveryProcessingResult.Completed;
			}

			UserDeletedDeliveryDto message = new(delivery.Id, delivery.ExternalUserId, delivery.AttemptCount);
			await dispatcher.DispatchAsync(project, ProjectDeliveryEventTypes.UserDeleted, delivery.Id, delivery.AttemptCount, message, cancellationToken);
			await deliveryRepository.DeleteAsync(delivery.Id, cancellationToken);
			return UserDeletionDeliveryProcessingResult.Completed;
		}
		catch (Exception exception) when (exception is not OperationCanceledException)
		{
			await deliveryRepository.ScheduleRetryAsync(
				delivery.Id,
				delivery.AttemptCount,
				DateTimeOffset.UtcNow.Add(DeliveryRetryPolicy.GetDelay(delivery.AttemptCount)),
				DeliveryRetryPolicy.FormatError(exception),
				cancellationToken);
			return new UserDeletionDeliveryProcessingResult(exception);
		}
	}
}

/// <summary>Результат обробки outbox-події видалення користувача.</summary>
public sealed record UserDeletionDeliveryProcessingResult(Exception? Error)
{
	/// <summary>Успішне завершення.</summary>
	public static UserDeletionDeliveryProcessingResult Completed { get; } = new((Exception?)null);
	/// <summary>Чи завершилась обробка помилкою.</summary>
	public bool IsFailed => Error is not null;
}
