using ZyunSoft.Identity.ApiClient.Contracts.Constants;
using ZyunSoft.Identity.ApiClient.Contracts.Dtos.User;
using ZyunSoft.Identity.Service.Features.Project;
using ZyunSoft.Identity.Service.Features.Project.AuthCompletion.Enums;
using ZyunSoft.Identity.Service.Features.User.NicknameDelivery;
using ZyunSoft.Identity.Service.Workflows.Delivery;
using ZyunSoft.Identity.Service.Workflows.ProjectDelivery;

using UserNicknameChangedDeliveryRecord = ZyunSoft.Identity.Service.Features.User.NicknameDelivery.UserNicknameChangedDelivery;

namespace ZyunSoft.Identity.Service.Workflows.UserAccountManagement.UserNicknameDelivery;

/// <summary>Доставляє одну outbox-подію зміни нікнейма.</summary>
public sealed class ProcessUserNicknameChangedDeliveryWorkflow(
	UserNicknameChangedDeliveryRepository deliveryRepository,
	ProjectRepository projectRepository,
	ProjectDeliveryDispatcher dispatcher)
{
	private const string SeedProjectExternalIdEnvironmentVariable = "MIGRATOR_SEED_PROJECT_EXTERNAL_ID";
	/// <summary>Доставляє подію або планує повторну спробу.</summary>
	public async Task<UserNicknameChangedDeliveryProcessingResult> ExecuteAsync(UserNicknameChangedDeliveryRecord delivery, CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(delivery);

		try
		{
			Project? project = await projectRepository.FindByIdAsync(delivery.ProjectId, cancellationToken);
			if (project is null
				|| project.Data.AuthCompletion.Type == ProjectAuthCompletionType.Disabled
				|| project.Data.ExternalId.Value == GetServiceProjectExternalId())
			{
				await deliveryRepository.DeleteAsync(delivery.Id, cancellationToken);
				return UserNicknameChangedDeliveryProcessingResult.Completed;
			}

			UserNicknameChangedDeliveryDto message = new(
				delivery.Id, delivery.ExternalUserId, delivery.PreviousNickname, delivery.Nickname, delivery.AttemptCount);
			await dispatcher.DispatchAsync(project, ProjectDeliveryEventTypes.UserNicknameChanged, delivery.Id, delivery.AttemptCount, message, cancellationToken);
			await deliveryRepository.DeleteAsync(delivery.Id, cancellationToken);
			return UserNicknameChangedDeliveryProcessingResult.Completed;
		}
		catch (Exception exception) when (exception is not OperationCanceledException)
		{
			await deliveryRepository.ScheduleRetryAsync(
				delivery.Id, delivery.AttemptCount, DateTimeOffset.UtcNow.Add(DeliveryRetryPolicy.GetDelay(delivery.AttemptCount)),
				DeliveryRetryPolicy.FormatError(exception), cancellationToken);
			return new UserNicknameChangedDeliveryProcessingResult(exception);
		}
	}

	private static Guid GetServiceProjectExternalId()
	{
		var value = Environment.GetEnvironmentVariable(SeedProjectExternalIdEnvironmentVariable);
		return Guid.TryParse(value, out Guid externalId)
			? externalId
			: throw new InvalidOperationException($"Змінна середовища {SeedProjectExternalIdEnvironmentVariable} має містити UUID.");
	}
}

/// <summary>Результат обробки outbox-події зміни нікнейма.</summary>
public sealed record UserNicknameChangedDeliveryProcessingResult(Exception? Error)
{
	/// <summary>Успішне завершення.</summary>
	public static UserNicknameChangedDeliveryProcessingResult Completed { get; } = new((Exception?)null);
	/// <summary>Чи завершилась обробка помилкою.</summary>
	public bool IsFailed => Error is not null;
}
