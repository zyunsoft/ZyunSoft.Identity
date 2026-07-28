using ZyunSoft.Identity.Service.Features.Session.ProjectAccess;
using ZyunSoft.Identity.Service.Features.User;
using ZyunSoft.Identity.Service.Features.User.NicknameDelivery;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.Nickname;

using UserNicknameChangedDeliveryRecord = ZyunSoft.Identity.Service.Features.User.NicknameDelivery.UserNicknameChangedDelivery;

namespace ZyunSoft.Identity.Service.Workflows.UserAccountManagement.UserNicknameDelivery;

/// <summary>Створює outbox-події зміни нікнейма для проєктів з історії доступу користувача.</summary>
public sealed class EnqueueUserNicknameChangedDeliveriesWorkflow(
	UserProjectAccessRepository projectAccessRepository,
	UserNicknameChangedDeliveryRepository deliveryRepository)
{
	private static readonly TimeSpan DeliveryLifetime = TimeSpan.FromDays(7);

	/// <summary>Додає по одній події для кожного проєкта.</summary>
	public async Task ExecuteAsync(User user, Nickname previousNickname, CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(user);
		ArgumentNullException.ThrowIfNull(previousNickname);

		IReadOnlyCollection<ProjectId> projectIds = await projectAccessRepository.FindProjectIdsByUserIdAsync(user.Id, cancellationToken);
		DateTimeOffset now = DateTimeOffset.UtcNow;
		foreach (ProjectId projectId in projectIds)
		{
			await deliveryRepository.EnqueueAsync(new UserNicknameChangedDeliveryRecord(
				Guid.NewGuid(), user.Data.ExternalId.Value, previousNickname.Value, user.Data.Nickname.Value,
				projectId, 0, now, now.Add(DeliveryLifetime), null), cancellationToken);
		}
	}
}
