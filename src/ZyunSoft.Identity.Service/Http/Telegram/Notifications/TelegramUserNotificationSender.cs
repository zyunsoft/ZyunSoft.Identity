using System.Net;
using System.Text.Json;

using ZyunSoft.Identity.Service.Features.User;
using ZyunSoft.Identity.Service.Features.User.ExternalAccount;
using ZyunSoft.Identity.Service.Features.User.ExternalAccount.Telegram;
using ZyunSoft.Identity.Service.Features.User.ExternalAccount.Telegram.Exceptions;
using ZyunSoft.Identity.Service.Features.User.Notifications;
using ZyunSoft.Identity.Service.Features.User.Notifications.Delivery;
using ZyunSoft.Identity.Service.Features.User.Notifications.Payloads;
using ZyunSoft.Identity.Service.SharedKernel.Enums;
using ZyunSoft.Identity.Service.Workflows.UserNotifications;

namespace ZyunSoft.Identity.Service.Http.Telegram.Notifications;

/// <summary>Надсилає користувацькі security-сповіщення через Telegram.</summary>
internal sealed class TelegramUserNotificationSender(
	TelegramBotClient telegramBotClient,
	JsonSerializerOptions jsonSerializerOptions,
	ILogger<TelegramUserNotificationSender> logger) : UserNotificationSender
{
	public override UserNotificationChannel Channel => UserNotificationChannel.Telegram;

	public override async Task SendAsync(
		User user,
		UserNotificationDelivery delivery,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(user);
		ArgumentNullException.ThrowIfNull(delivery);
		switch (delivery.Type)
		{
			case UserNotificationType.SessionCreated:
				SessionCreatedNotificationPayload payload = JsonSerializer.Deserialize<SessionCreatedNotificationPayload>(
					delivery.Payload,
					jsonSerializerOptions)
					?? throw new JsonException("Payload сповіщення про сесію порожній.");
				var sessionCreatedChatId = GetTelegramChatId(user);
				if (sessionCreatedChatId is null)
				{
					return;
				}

				await TrySendAsync(
					() => telegramBotClient.SendSessionCreatedNotificationAsync(
						sessionCreatedChatId.Value,
						payload,
						cancellationToken));
				return;
			case UserNotificationType.ProviderLinked:
			case UserNotificationType.ProviderUnlinked:
				ProviderChangedNotificationPayload providerChangedPayload =
					JsonSerializer.Deserialize<ProviderChangedNotificationPayload>(delivery.Payload, jsonSerializerOptions)
					?? throw new JsonException("Payload сповіщення про спосіб входу порожній.");
				var providerChangedChatId = providerChangedPayload.Type == UserNotificationType.ProviderUnlinked
					&& providerChangedPayload.Provider == Provider.Telegram
					&& providerChangedPayload.ProviderId is not null
					? TelegramChatId.FromProviderId(providerChangedPayload.ProviderId).Value
					: GetTelegramChatId(user);
				if (providerChangedChatId is null)
				{
					return;
				}
				await TrySendAsync(
					() => telegramBotClient.SendProviderChangedNotificationAsync(
						providerChangedChatId.Value,
						providerChangedPayload,
						cancellationToken));
				return;
			case UserNotificationType.AuthorizationRequestReceived:
				AuthorizationRequestReceivedNotificationPayload authorizationRequestPayload = JsonSerializer.Deserialize<AuthorizationRequestReceivedNotificationPayload>(
					delivery.Payload,
					jsonSerializerOptions)
					?? throw new JsonException("Payload сповіщення про запит на авторизацію порожній.");
				var authorizationRequestChatId = GetTelegramChatId(user);
				if (authorizationRequestChatId is null)
				{
					return;
				}

				await TrySendAsync(
					async () =>
					{
						_ = await telegramBotClient.SendAuthorizationRequestNotificationAsync(
							authorizationRequestChatId.Value,
							authorizationRequestPayload,
							cancellationToken);
					});
				return;
			default:
				throw new InvalidOperationException($"Тип сповіщення {delivery.Type} не підтримується Telegram.");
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

	private async Task TrySendAsync(Func<Task> sendAsync)
	{
		ArgumentNullException.ThrowIfNull(sendAsync);
		try
		{
			await sendAsync();
		}
		catch (HttpRequestException exception) when (
			exception.StatusCode is HttpStatusCode.BadRequest
			or HttpStatusCode.Forbidden
			or HttpStatusCode.NotFound)
		{
			logger.LogWarning(exception, "Telegram не прийняв security-сповіщення (HTTP {StatusCode}).", exception.StatusCode);
		}
	}
}
