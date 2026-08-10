using System.Text.Json;

using ZyunSoft.Identity.Service.Features.User.Notifications;
using ZyunSoft.Identity.Service.Features.User.Notifications.Payloads;
using ZyunSoft.Identity.Service.Platform.Time;
using ZyunSoft.Identity.Service.SharedKernel.Enums;

namespace ZyunSoft.Identity.Service.Http.Discord;

/// <summary>Клієнт Discord Bot API для персональних сповіщень.</summary>
public sealed class DiscordBotClient(IHttpClientFactory httpClientFactory, DiscordBotOptions options)
{
	private const string ClientName = "DiscordBot";

	/// <summary>Надсилає сповіщення про створення сесії.</summary>
	public async Task SendSessionCreatedNotificationAsync(
		string providerId,
		SessionCreatedNotificationPayload payload,
		CancellationToken cancellationToken = default)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(providerId);
		ArgumentNullException.ThrowIfNull(payload);
		var channelId = await CreateDirectMessageAsync(providerId, cancellationToken);
		await SendMessageAsync(channelId, new
		{
			embeds = new[]
			{
				new
				{
					title = "🔐 Новий вхід до облікового запису",
					description = "Зафіксовано нову активну сесію.",
					color = 0x35C79A,
					fields = new[]
					{
						new { name = "📦 Проєкт", value = $"**{payload.ProjectName}**", inline = false },
						new { name = "🔑 Спосіб входу", value = $"**{GetProvider(payload.Provider)}**", inline = true },
						new { name = "🌐 IP-адреса", value = $"`{payload.IpAddress}`", inline = true },
						new { name = "🕒 Час", value = KyivTime.Format(payload.CreatedAt, "dd.MM.yyyy HH:mm"), inline = true }
					},
					footer = new { text = $"Zyun ID • керування сесією\nID: {payload.SessionId:D}" }
				}
			},
			components = new[]
			{
				new { type = 1, components = new object[]
				{
					new { type = 2, style = 4, label = "🚪 Завершити сесію", custom_id = $"session_logout_request:{payload.SessionId:D}" }
				} }
			}
		}, cancellationToken);
	}

	/// <summary>Надсилає сповіщення про зміну способу входу.</summary>
	public async Task SendProviderChangedNotificationAsync(string providerId, ProviderChangedNotificationPayload payload, CancellationToken cancellationToken = default)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(providerId);
		ArgumentNullException.ThrowIfNull(payload);
		var channelId = await CreateDirectMessageAsync(providerId, cancellationToken);
		var action = payload.Type == UserNotificationType.ProviderLinked ? "прив’язано" : "відв’язано";
		await SendMessageAsync(channelId, new
		{
			embeds = new[]
			{
				new
				{
					title = payload.Type == UserNotificationType.ProviderLinked ? "🔗 Спосіб входу прив’язано" : "🔓 Спосіб входу відв’язано",
					description = $"Провайдер: **{GetProvider(payload.Provider)}**\nЧас: **{KyivTime.Format(payload.OccurredAt, "dd.MM.yyyy HH:mm")}**",
					color = payload.Type == UserNotificationType.ProviderLinked ? 0x35C79A : 0xE05A6D
				}
			}
		}, cancellationToken);
	}

	/// <summary>Надсилає сповіщення про новий запит на авторизацію.</summary>
	public async Task SendAuthorizationRequestNotificationAsync(string providerId, AuthorizationRequestReceivedNotificationPayload payload, CancellationToken cancellationToken = default)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(providerId);
		ArgumentNullException.ThrowIfNull(payload);
		var channelId = await CreateDirectMessageAsync(providerId, cancellationToken);
		var description = $"📦 Проєкт: **{payload.ProjectName}**"
			+ (string.IsNullOrWhiteSpace(payload.ProjectDescription) ? string.Empty : $"\n📝 Опис: {payload.ProjectDescription}")
			+ $"\n🌐 IP-адреса: `{payload.IpAddress}`\n🕒 Час: **{KyivTime.Format(payload.CreatedAt, "dd.MM.yyyy HH:mm")}**";
		await SendMessageAsync(channelId, new { embeds = new[] { new { title = "🛡️ Новий запит на авторизацію", description, color = 0x55B9E8, footer = new { text = $"Zyun ID • запит на авторизацію\nID: {payload.FlowId:D}" } } }, components = AuthAuthorizationRequestComponents(payload.FlowId) }, cancellationToken);
	}

	/// <summary>
	/// Перевіряє, чи може бот відкрити приватний канал із користувачем.
	/// Повідомлення при цьому не надсилається.
	/// </summary>
	public async Task<bool> CanOpenDirectMessageAsync(
		string userId,
		CancellationToken cancellationToken = default)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(userId);
		try
		{
			_ = await CreateDirectMessageAsync(userId, cancellationToken);
			return true;
		}
		catch (HttpRequestException)
		{
			return false;
		}
		catch (JsonException)
		{
			return false;
		}
		catch (ArgumentException)
		{
			return false;
		}
	}

	private async Task<string> CreateDirectMessageAsync(string userId, CancellationToken cancellationToken)
	{
		using HttpResponseMessage response = await Client().PostAsJsonAsync("users/@me/channels", new { recipient_id = userId }, cancellationToken);
		_ = response.EnsureSuccessStatusCode();
		using JsonDocument document = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(cancellationToken), cancellationToken: cancellationToken);
		return document.RootElement.GetProperty("id").GetString() ?? throw new JsonException("Discord не повернув ID каналу.");
	}

	private async Task SendMessageAsync(string channelId, object body, CancellationToken cancellationToken)
	{
		using HttpResponseMessage response = await Client().PostAsJsonAsync($"channels/{channelId}/messages", body, cancellationToken);
		_ = response.EnsureSuccessStatusCode();
	}

	private HttpClient Client()
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(options.Token);
		HttpClient client = httpClientFactory.CreateClient(ClientName);
		client.DefaultRequestHeaders.Authorization = new("Bot", options.Token);
		return client;
	}

	private static string GetProvider(Provider provider)
	{
		return provider switch
		{
			Provider.Discord => "Discord",
			Provider.Telegram => "Telegram",
			Provider.Google => "Google",
			Provider.None => throw new NotImplementedException(),
			_ => provider.ToString()
		};
	}

	private static object[] AuthAuthorizationRequestComponents(Guid flowId)
	{
		return
		[
			new
			{
				type = 1,
				components = new object[]
				{
					new { type = 2, style = 3, label = "✅ Підтвердити", custom_id = $"auth_request_confirm:{flowId:D}" },
					new { type = 2, style = 4, label = "❌ Відхилити", custom_id = $"auth_request_reject:{flowId:D}" }
				}
			}
		];
	}
}
