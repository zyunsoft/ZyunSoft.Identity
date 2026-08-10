using System.Text.Json;

using ZyunSoft.Identity.Service.Features.User;
using ZyunSoft.Identity.Service.Features.User.Notifications;
using ZyunSoft.Identity.Service.Features.User.Notifications.Delivery;
using ZyunSoft.Identity.Service.Features.User.Notifications.Payloads;
using ZyunSoft.Identity.Service.SharedKernel.Enums;

namespace ZyunSoft.Identity.Service.Workflows.UserNotifications;

/// <summary>Створює outbox-записи сповіщень про зміну способів входу.</summary>
public sealed class EnqueueProviderChangedNotificationWorkflow(
	UserNotificationSubscriptionRepository subscriptionRepository,
	UserNotificationDeliveryRepository deliveryRepository,
	JsonSerializerOptions jsonSerializerOptions)
{
	/// <summary>Додає сповіщення для всіх активних каналів користувача.</summary>
	public async Task ExecuteAsync(
		User user,
		Provider provider,
		UserNotificationType type,
		string? providerId = null,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(user);
		if (type is not (UserNotificationType.ProviderLinked or UserNotificationType.ProviderUnlinked))
		{
			throw new ArgumentOutOfRangeException(nameof(type));
		}

		UserNotificationSubscription[] subscriptions = [.. (await subscriptionRepository.FindByUserIdAsync(user.Id, cancellationToken))
			.Where(subscription => subscription.Type == type)];
		if (subscriptions.Length == 0)
		{
			return;
		}

		DateTimeOffset now = DateTimeOffset.UtcNow;
		ProviderChangedNotificationPayload payload = new(provider, type, now, providerId);
		var serializedPayload = JsonSerializer.Serialize(payload, jsonSerializerOptions);
		foreach (UserNotificationSubscription subscription in subscriptions)
		{
			await deliveryRepository.EnqueueAsync(
				new UserNotificationDelivery(
					Guid.NewGuid(),
					user.Id,
					subscription.Channel,
					type,
					serializedPayload,
					0,
					now,
					now.AddDays(1),
					null),
				cancellationToken);
		}
	}
}
