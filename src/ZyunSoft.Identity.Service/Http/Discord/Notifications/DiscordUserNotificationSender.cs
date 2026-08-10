using System.Text.Json;

using ZyunSoft.Identity.Service.Features.User;
using ZyunSoft.Identity.Service.Features.User.ExternalAccount;
using ZyunSoft.Identity.Service.Features.User.Notifications;
using ZyunSoft.Identity.Service.Features.User.Notifications.Delivery;
using ZyunSoft.Identity.Service.Features.User.Notifications.Payloads;
using ZyunSoft.Identity.Service.SharedKernel.Enums;
using ZyunSoft.Identity.Service.Workflows.UserNotifications;

namespace ZyunSoft.Identity.Service.Http.Discord.Notifications;

/// <summary>Надсилає користувацькі сповіщення через Discord.</summary>
internal sealed class DiscordUserNotificationSender(DiscordBotClient client, JsonSerializerOptions serializerOptions) : UserNotificationSender
{
	public override UserNotificationChannel Channel => UserNotificationChannel.Discord;

	public override async Task SendAsync(User user, UserNotificationDelivery delivery, CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(user);
		ArgumentNullException.ThrowIfNull(delivery);
		switch (delivery.Type)
		{
			case UserNotificationType.SessionCreated:
				UserExternalAccount? sessionAccount = user.Data.FindExternalAccount(Provider.Discord);
				if (sessionAccount is null)
				{
					return;
				}
				await client.SendSessionCreatedNotificationAsync(sessionAccount.ProviderIdentity.ProviderId, Deserialize<SessionCreatedNotificationPayload>(delivery.Payload), cancellationToken);
				break;
			case UserNotificationType.ProviderLinked:
			case UserNotificationType.ProviderUnlinked:
				ProviderChangedNotificationPayload changedPayload = Deserialize<ProviderChangedNotificationPayload>(delivery.Payload);
				var providerId = changedPayload.Type == UserNotificationType.ProviderUnlinked
					&& changedPayload.Provider == Provider.Discord
					&& changedPayload.ProviderId is not null
					? changedPayload.ProviderId
					: user.Data.FindExternalAccount(Provider.Discord)?.ProviderIdentity.ProviderId;
				if (providerId is null)
				{
					return;
				}
				await client.SendProviderChangedNotificationAsync(providerId, changedPayload, cancellationToken);
				break;
			case UserNotificationType.AuthorizationRequestReceived:
				UserExternalAccount? authorizationAccount = user.Data.FindExternalAccount(Provider.Discord);
				if (authorizationAccount is null)
				{
					return;
				}
				await client.SendAuthorizationRequestNotificationAsync(authorizationAccount.ProviderIdentity.ProviderId, Deserialize<AuthorizationRequestReceivedNotificationPayload>(delivery.Payload), cancellationToken);
				break;
			default:
				throw new InvalidOperationException($"Тип сповіщення {delivery.Type} не підтримується Discord.");
		}
	}

	private T Deserialize<T>(string payload)
	{
		return JsonSerializer.Deserialize<T>(payload, serializerOptions) ?? throw new JsonException("Payload сповіщення порожній.");
	}
}
