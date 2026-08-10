namespace ZyunSoft.Identity.Service.Http.Discord;

/// <summary>Налаштування Discord-бота.</summary>
public sealed class DiscordBotOptions
{
	/// <summary>Токен Discord-бота.</summary>
	public string? Token { get; set; }
	/// <summary>Ідентифікатор Discord-застосунку.</summary>
	public string? ApplicationId { get; set; }
	/// <summary>Публічний ключ для перевірки Discord interactions.</summary>
	public string? PublicKey { get; set; }
	/// <summary>Публічна адреса Identity-сервісу.</summary>
	public string? PublicBaseUrl { get; set; }

	/// <summary>Повертає true, якщо налаштовано всі параметри Discord.</summary>
	public bool IsConfigured => !string.IsNullOrWhiteSpace(Token)
		&& !string.IsNullOrWhiteSpace(ApplicationId)
		&& !string.IsNullOrWhiteSpace(PublicKey);

	/// <summary>Повертає true, якщо сервіс може перевіряти Discord interactions.</summary>
	public bool IsInteractionsConfigured => !string.IsNullOrWhiteSpace(PublicKey);

	/// <summary>Повертає посилання на додавання бота до Discord.</summary>
	public Uri? GetBotUri()
	{
		if (string.IsNullOrWhiteSpace(ApplicationId))
		{
			return null;
		}

		// User Install: застосунок додається особистому користувачу, без встановлення в сервер.
		return new Uri(
			$"https://discord.com/oauth2/authorize?client_id={Uri.EscapeDataString(ApplicationId.Trim())}&integration_type=1&scope=applications.commands",
			UriKind.Absolute);
	}

	/// <summary>Повертає URL endpoint для Discord interactions.</summary>
	public Uri GetInteractionsUri()
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(PublicBaseUrl);
		return new Uri(new Uri(PublicBaseUrl, UriKind.Absolute), "/api/discord/interactions");
	}
}
