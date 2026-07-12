namespace ZyunSoft.Identity.Service.Features.AuthFlow.Provider.Telegram.Infrastructure;

/// <summary>
/// Налаштування Telegram-автентифікації з environment змінних.
/// </summary>
public sealed class TelegramEnvironmentOptions
{
	/// <summary>
	/// Ідентифікатор Telegram OAuth клієнта.
	/// </summary>
	public string ClientId { get; set; } = string.Empty;

	/// <summary>
	/// Секрет Telegram OAuth клієнта.
	/// </summary>
	public string ClientSecret { get; set; } = string.Empty;

	/// <summary>
	/// Токен Telegram-бота.
	/// </summary>
	public string BotToken { get; set; } = string.Empty;

	/// <summary>
	/// Username Telegram-бота.
	/// </summary>
	public string BotUsername { get; set; } = string.Empty;
}
