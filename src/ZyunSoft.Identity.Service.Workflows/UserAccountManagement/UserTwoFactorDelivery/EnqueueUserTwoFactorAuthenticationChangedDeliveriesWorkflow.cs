using ZyunSoft.Identity.Service.Features.Session.ProjectAccess;
using ZyunSoft.Identity.Service.Features.User;
using ZyunSoft.Identity.Service.Features.User.TwoFactorDelivery;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;

namespace ZyunSoft.Identity.Service.Workflows.UserAccountManagement.UserTwoFactorDelivery;

/// <summary>Створює outbox-події зміни 2FA для проєктів з історії доступу користувача.</summary>
public sealed class EnqueueUserTwoFactorAuthenticationChangedDeliveriesWorkflow(
	UserProjectAccessRepository projectAccessRepository,
	UserTwoFactorAuthenticationChangedDeliveryRepository deliveryRepository)
{
	private static readonly TimeSpan DeliveryLifetime = TimeSpan.FromDays(7);

	/// <summary>Додає події для всіх проєктів, які мають доступ до користувача.</summary>
	public async Task ExecuteAsync(User user, bool enabled, CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(user);
		IReadOnlyCollection<ProjectId> projectIds = await projectAccessRepository.FindProjectIdsByUserIdAsync(user.Id, cancellationToken);
		DateTimeOffset now = DateTimeOffset.UtcNow;
		foreach (ProjectId projectId in projectIds)
		{
			await deliveryRepository.EnqueueAsync(new UserTwoFactorAuthenticationChangedDelivery(Guid.NewGuid(), user.Data.ExternalId.Value, enabled, projectId, 0, now, now.Add(DeliveryLifetime), null), cancellationToken);
		}
	}
}
