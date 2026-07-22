using System.Security.Cryptography;
using System.Text;

namespace ZyunSoft.Identity.Service.Http.Telegram;

/// <summary>
/// Налаштування Telegram-бота та Mini App.
/// </summary>
public sealed class TelegramBotOptions
{
	/// <summary>Токен Telegram-бота.</summary>
	public string? Token { get; set; }

	/// <summary>Публічне ім'я Telegram-бота без символу @.</summary>
	public string? Username { get; set; }

	/// <summary>Публічна базова адреса Identity.</summary>
	public string? PublicBaseUrl { get; set; }

	/// <summary>Явна адреса Telegram webhook, якщо вона відрізняється від стандартної.</summary>
	public string? WebhookUrl { get; set; }

	/// <summary>Явна адреса Telegram Mini App, якщо вона відрізняється від стандартної.</summary>
	public string? WebAppUrl { get; set; }

	/// <summary>Секрет, яким Telegram підписує webhook-запити.</summary>
	public string? WebhookSecret { get; set; }

	/// <summary>Чи налаштований бот.</summary>
	public bool IsConfigured => !string.IsNullOrWhiteSpace(Token)
		&& !string.IsNullOrWhiteSpace(PublicBaseUrl);

	/// <summary>Повертає адресу webhook.</summary>
	public Uri GetWebhookUri()
	{
		return GetUri(WebhookUrl, "/api/telegram/webhook");
	}

	/// <summary>Повертає адресу Mini App.</summary>
	public Uri GetWebAppUri()
	{
		return GetUri(WebAppUrl, "/api/telegram/webapp");
	}

	/// <summary>Повертає адресу Mini App для конкретного адресного запиту.</summary>
	public Uri GetAuthorizationRequestWebAppUri(Guid flowId)
	{
		Uri uri = GetUri(WebAppUrl, "/api/telegram/webapp/authorization-request");
		var separator = string.IsNullOrEmpty(uri.Query) ? "?" : "&";
		return new Uri($"{uri.AbsoluteUri}{separator}flowId={flowId:D}", UriKind.Absolute);
	}

	/// <summary>Повертає публічну адресу діалогу з ботом, якщо задано його ім'я.</summary>
	/// <returns>Адреса бота або <c>null</c>, якщо публічне ім'я не налаштовано.</returns>
	public Uri? GetBotUri()
	{
		if (string.IsNullOrWhiteSpace(Username))
		{
			return null;
		}

		return new Uri($"https://t.me/{Username.Trim().TrimStart('@')}", UriKind.Absolute);
	}

	/// <summary>Повертає стабільний секрет webhook.</summary>
	public string GetWebhookSecret()
	{
		if (!string.IsNullOrWhiteSpace(WebhookSecret))
		{
			return WebhookSecret.Trim();
		}

		ArgumentException.ThrowIfNullOrWhiteSpace(Token);
		return Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(Token)))
			.TrimEnd('=')
			.Replace('+', '-')
			.Replace('/', '_');
	}

	private Uri GetUri(string? explicitUrl, string defaultPath)
	{
		if (Uri.TryCreate(explicitUrl, UriKind.Absolute, out Uri? uri))
		{
			return uri;
		}

		ArgumentException.ThrowIfNullOrWhiteSpace(PublicBaseUrl);
		return new Uri(new Uri(PublicBaseUrl, UriKind.Absolute), defaultPath);
	}
}
