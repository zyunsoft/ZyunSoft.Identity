using ZyunSoft.Identity.ApiClient.Contracts.Constants;
using ZyunSoft.Identity.ApiClient.Contracts.Dtos.User;
using ZyunSoft.Identity.Service.Features.Project;
using ZyunSoft.Identity.Service.Features.Project.AuthCompletion.Enums;
using ZyunSoft.Identity.Service.Features.User.TwoFactorDelivery;
using ZyunSoft.Identity.Service.Workflows.Delivery;
using ZyunSoft.Identity.Service.Workflows.ProjectDelivery;

namespace ZyunSoft.Identity.Service.Workflows.UserAccountManagement.UserTwoFactorDelivery;

/// <summary>Доставляє одну outbox-подію зміни 2FA.</summary>
public sealed class ProcessUserTwoFactorAuthenticationChangedDeliveryWorkflow(
	UserTwoFactorAuthenticationChangedDeliveryRepository deliveryRepository,
	ProjectRepository projectRepository,
	ProjectDeliveryDispatcher dispatcher)
{
	private const string SeedProjectExternalIdEnvironmentVariable = "MIGRATOR_SEED_PROJECT_EXTERNAL_ID";

	/// <summary>Доставляє подію або планує повторну спробу.</summary>
	public async Task<ProcessingResult> ExecuteAsync(UserTwoFactorAuthenticationChangedDelivery delivery, CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(delivery);
		try
		{
			Project? project = await projectRepository.FindByIdAsync(delivery.ProjectId, cancellationToken);
			if (project is null || project.Data.AuthCompletion.Type == ProjectAuthCompletionType.Disabled || project.Data.ExternalId.Value == GetServiceProjectExternalId())
			{
				await deliveryRepository.DeleteAsync(delivery.Id, cancellationToken);
				return ProcessingResult.Completed;
			}
			UserTwoFactorAuthenticationChangedDeliveryDto message = new(delivery.Id, delivery.ExternalUserId, delivery.Enabled, delivery.AttemptCount);
			var eventType = delivery.Enabled
				? ProjectDeliveryEventTypes.UserTwoFactorAuthenticationEnabled
				: ProjectDeliveryEventTypes.UserTwoFactorAuthenticationDisabled;
			await dispatcher.DispatchAsync(project, eventType, delivery.Id, delivery.AttemptCount, message, cancellationToken);
			await deliveryRepository.DeleteAsync(delivery.Id, cancellationToken);
			return ProcessingResult.Completed;
		}
		catch (Exception exception) when (exception is not OperationCanceledException)
		{
			await deliveryRepository.ScheduleRetryAsync(delivery.Id, delivery.AttemptCount, DateTimeOffset.UtcNow.Add(DeliveryRetryPolicy.GetDelay(delivery.AttemptCount)), DeliveryRetryPolicy.FormatError(exception), cancellationToken);
			return new ProcessingResult(exception);
		}
	}

	private static Guid GetServiceProjectExternalId()
	{
		var value = Environment.GetEnvironmentVariable(SeedProjectExternalIdEnvironmentVariable);
		return Guid.TryParse(value, out Guid externalId) ? externalId : throw new InvalidOperationException($"Змінна середовища {SeedProjectExternalIdEnvironmentVariable} має містити UUID.");
	}
}

/// <summary>Результат обробки outbox-події зміни 2FA.</summary>
public sealed record ProcessingResult(Exception? Error)
{
	/// <summary>Успішне завершення.</summary>
	public static ProcessingResult Completed { get; } = new((Exception?)null);
	/// <summary>Чи завершилась обробка помилкою.</summary>
	public bool IsFailed => Error is not null;
}
