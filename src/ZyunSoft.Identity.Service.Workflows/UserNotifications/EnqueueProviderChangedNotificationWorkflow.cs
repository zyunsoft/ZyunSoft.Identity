using System.Text.Json;

using ZyunSoft.Identity.Service.Features.User;
using ZyunSoft.Identity.Service.Features.User.ExternalAccount;
using ZyunSoft.Identity.Service.Features.User.ExternalAccount.Telegram;
using ZyunSoft.Identity.Service.Features.User.ExternalAccount.Telegram.Exceptions;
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
	/// <summary>Додає сповіщення для активних Telegram-підписок користувача.</summary>
	public async Task ExecuteAsync(
		User user,
		Provider provider,
		UserNotificationType type,
		long? telegramChatId = null,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(user);
		if (type is not (UserNotificationType.ProviderLinked or UserNotificationType.ProviderUnlinked))
		{
			throw new ArgumentOutOfRangeException(nameof(type));
		}

		UserNotificationSubscription[] subscriptions = [.. (await subscriptionRepository.FindByUserIdAsync(
			user.Id,
			cancellationToken)).Where(subscription =>
			subscription.Channel == UserNotificationChannel.Telegram
			&& subscription.Type == type)];
		if (subscriptions.Length == 0)
		{
			return;
		}

		var chatId = telegramChatId ?? GetTelegramChatId(user);
		if (chatId is null)
		{
			return;
		}
		DateTimeOffset now = DateTimeOffset.UtcNow;
		ProviderChangedNotificationPayload payload = new(provider, type, chatId.Value, now);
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

	private static long? GetTelegramChatId(User user)
	{
		UserExternalAccount? account = user.Data.FindExternalAccount(Provider.Telegram);
		if (account is null)
		{
			return null;
		}

		try
		{
			return TelegramChatId.FromProviderId(account.ProviderIdentity.ProviderId).Value;
		}
		catch (TelegramChatIdInvalidException)
		{
			return null;
		}
	}
}
