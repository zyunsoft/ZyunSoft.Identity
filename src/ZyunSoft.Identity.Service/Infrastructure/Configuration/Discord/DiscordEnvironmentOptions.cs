namespace ZyunSoft.Identity.Service.Infrastructure.Configuration.Discord;

/// <summary>
/// Налаштування Discord-автентифікації з environment змінних.
/// </summary>
public sealed class DiscordEnvironmentOptions
{
	/// <summary>
	/// Ідентифікатор клієнта Discord.
	/// </summary>
	public string ClientId { get; set; } = string.Empty;

	/// <summary>
	/// Секрет клієнта Discord.
	/// </summary>
	public string ClientSecret { get; set; } = string.Empty;
}
