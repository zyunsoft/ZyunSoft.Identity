namespace ZyunSoft.Identity.Service.Razor.Services.ExternalAuthentication.Telegram;

/// <summary>
/// Налаштування Telegram OAuth.
/// </summary>
internal sealed class TelegramAuthenticationOptions
{
	/// <summary>
	/// Ідентифікатор клієнта, виданий BotFather.
	/// </summary>
	public string? ClientId { get; set; }

	/// <summary>
	/// Секрет клієнта, виданий BotFather.
	/// </summary>
	public string? ClientSecret { get; set; }

}
