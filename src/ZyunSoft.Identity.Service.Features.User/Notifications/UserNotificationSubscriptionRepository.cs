using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;

namespace ZyunSoft.Identity.Service.Features.User.Notifications;

/// <summary>Зберігає налаштування користувацьких сповіщень.</summary>
public abstract class UserNotificationSubscriptionRepository
{
	/// <summary>Повертає всі підписки користувача.</summary>
	public abstract Task<IReadOnlyCollection<UserNotificationSubscription>> FindByUserIdAsync(
		UserId userId,
		CancellationToken cancellationToken = default);

	/// <summary>Замінює підписки користувача, зберігаючи незмінені записи.</summary>
	public abstract Task ReplaceAsync(
		UserId userId,
		IReadOnlyCollection<UserNotificationSubscription> subscriptions,
		CancellationToken cancellationToken = default);
}
