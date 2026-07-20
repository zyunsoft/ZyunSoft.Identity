namespace ZyunSoft.Identity.Service.Razor.Services.ExternalAuthentication.Discord;

/// <summary>
/// Налаштування Discord OAuth.
/// </summary>
internal sealed class DiscordAuthenticationOptions
{
	/// <summary>
	/// Ідентифікатор Discord OAuth-клієнта.
	/// </summary>
	public string? ClientId { get; set; }

	/// <summary>
	/// Секрет Discord OAuth-клієнта.
	/// </summary>
	public string? ClientSecret { get; set; }
}
