using System.Globalization;
using System.Text.Json;

using ZyunSoft.Identity.Service.Features.User;
using ZyunSoft.Identity.Service.Features.User.ExternalAccount;
using ZyunSoft.Identity.Service.Features.User.Notifications;
using ZyunSoft.Identity.Service.Features.User.Notifications.Delivery;
using ZyunSoft.Identity.Service.Features.User.Notifications.Payloads;
using ZyunSoft.Identity.Service.SharedKernel.Enums;
using ZyunSoft.Identity.Service.Workflows.UserNotifications;

namespace ZyunSoft.Identity.Service.Http.Telegram.Notifications;

/// <summary>Надсилає користувацькі security-сповіщення через Telegram.</summary>
internal sealed class TelegramUserNotificationSender(
	TelegramBotClient telegramBotClient,
	JsonSerializerOptions jsonSerializerOptions) : UserNotificationSender
{
	public override UserNotificationChannel Channel => UserNotificationChannel.Telegram;

	public override async Task SendAsync(
		User user,
		UserNotificationDelivery delivery,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(user);
		ArgumentNullException.ThrowIfNull(delivery);
		UserExternalAccount account = user.Data.ExternalAccounts.Single(externalAccount =>
			externalAccount.ProviderIdentity.Provider == Provider.Telegram);
		if (!long.TryParse(account.ProviderIdentity.ProviderId, NumberStyles.None, CultureInfo.InvariantCulture, out var chatId))
		{
			throw new InvalidOperationException("Telegram provider ID користувача не є числом.");
		}

		switch (delivery.Type)
		{
			case UserNotificationType.SessionCreated:
				SessionCreatedNotificationPayload payload = JsonSerializer.Deserialize<SessionCreatedNotificationPayload>(
					delivery.Payload,
					jsonSerializerOptions)
					?? throw new JsonException("Payload сповіщення про сесію порожній.");
				await telegramBotClient.SendSessionCreatedNotificationAsync(chatId, payload, cancellationToken);
				return;
			default:
				throw new InvalidOperationException($"Тип сповіщення {delivery.Type} не підтримується Telegram.");
		}
	}
}
