namespace ZyunSoft.Identity.Service.Features.Project.AuthCompletion.Enums;

/// <summary>
/// Спосіб завершення авторизації для проєкта.
/// </summary>
public enum ProjectAuthCompletionType : long
{
	/// <summary>
	/// Автоматичне завершення вимкнене.
	/// </summary>
	Disabled = 0,

	/// <summary>
	/// Перенаправлення браузера на callback URL.
	/// </summary>
	Redirect = 1,

	/// <summary>
	/// Доставка через брокер повідомлень.
	/// </summary>
	MessageBroker = 2,
}
