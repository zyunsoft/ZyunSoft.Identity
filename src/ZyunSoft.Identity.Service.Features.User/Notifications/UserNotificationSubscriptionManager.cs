using ZyunSoft.Identity.Service.Features.User.Notifications.Exceptions;
using ZyunSoft.Identity.Service.SharedKernel.Enums;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;

namespace ZyunSoft.Identity.Service.Features.User.Notifications;

/// <summary>Керує підписками користувача на сповіщення.</summary>
public sealed class UserNotificationSubscriptionManager(
	UserRepository userRepository,
	UserNotificationSubscriptionRepository subscriptionRepository)
{
	/// <summary>Повертає підписки користувача.</summary>
	public Task<IReadOnlyCollection<UserNotificationSubscription>> GetAsync(
		UserId userId,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(userId);
		return subscriptionRepository.FindByUserIdAsync(userId, cancellationToken);
	}

	/// <summary>Замінює підписки користувача.</summary>
	public async Task UpdateAsync(
		UserId userId,
		IReadOnlyCollection<UserNotificationSubscription> subscriptions,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(userId);
		ArgumentNullException.ThrowIfNull(subscriptions);
		User user = await userRepository.GetByIdAsync(userId, cancellationToken);
		if (subscriptions.Any(subscription => subscription.Channel == UserNotificationChannel.Telegram)
			&& !user.Data.HasProvider(Provider.Telegram))
		{
			throw new UserNotificationChannelUnavailableException();
		}
		if (subscriptions.Any(subscription => subscription.Channel == UserNotificationChannel.Discord)
			&& !user.Data.HasProvider(Provider.Discord))
		{
			throw new UserNotificationChannelUnavailableException();
		}

		await subscriptionRepository.ReplaceAsync(userId, subscriptions, cancellationToken);
	}
}
