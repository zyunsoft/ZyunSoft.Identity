namespace ZyunSoft.Identity.Service.Domain.Shared.Enums;

/// <summary>
/// Провайдер аутентифікації користувача.
/// </summary>
[Flags]
public enum Provider : long
{
	/// <summary>
	/// Немає провайдера.
	/// </summary>
	None = 0,
	/// <summary>
	/// Провайдер для аутентифікації через Facebook.
	/// </summary>
	Discord = 1 << 0,
	/// <summary>
	/// Провайдер для аутентифікації через Telegram.
	/// </summary>
	Telegram = 1 << 1,
	/// <summary>
	/// Провайдер для аутентифікації через Google.
	/// </summary>
	Google = 1 << 2,
}
