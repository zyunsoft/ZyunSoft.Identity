using ZyunSoft.Identity.Service.Features.Session.ProjectAccess;
using ZyunSoft.Identity.Service.Features.User;
using ZyunSoft.Identity.Service.Features.User.DeletionDelivery;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;

using UserDeletionDeliveryRecord = ZyunSoft.Identity.Service.Features.User.DeletionDelivery.UserDeletionDelivery;

namespace ZyunSoft.Identity.Service.Workflows.UserAccountManagement.UserDeletionDelivery;

/// <summary>Створює outbox-події видалення для всіх проєктів з історії доступу користувача.</summary>
public sealed class EnqueueUserDeletionDeliveriesWorkflow(
	UserProjectAccessRepository projectAccessRepository,
	UserDeletionDeliveryRepository deliveryRepository)
{
	private static readonly TimeSpan DeliveryLifetime = TimeSpan.FromDays(7);

	/// <summary>Додає по одній події для кожного проєкта.</summary>
	public async Task ExecuteAsync(User user, CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(user);

		IReadOnlyCollection<ProjectId> projectIds = await projectAccessRepository.FindProjectIdsByUserIdAsync(user.Id, cancellationToken);
		DateTimeOffset now = DateTimeOffset.UtcNow;
		foreach (ProjectId projectId in projectIds)
		{
			await deliveryRepository.EnqueueAsync(
				new UserDeletionDeliveryRecord(Guid.NewGuid(), user.Data.ExternalId.Value, projectId, 0, now, now.Add(DeliveryLifetime), null),
				cancellationToken);
		}
	}
}
