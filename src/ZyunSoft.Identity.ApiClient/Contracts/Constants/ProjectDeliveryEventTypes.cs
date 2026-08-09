namespace ZyunSoft.Identity.ApiClient.Contracts.Constants;

/// <summary>Типи інтеграційних подій, які Identity доставляє проєктам.</summary>
public static class ProjectDeliveryEventTypes
{
	/// <summary>Auth flow підтверджено й він готовий до обміну на сесію.</summary>
	public const string AuthFlowConfirmed = "auth-flow.confirmed";

	/// <summary>Auth flow скасовано користувачем.</summary>
	public const string AuthFlowCancelled = "auth-flow.cancelled";

	/// <summary>Строк дії auth flow минув.</summary>
	public const string AuthFlowExpired = "auth-flow.expired";

	/// <summary>Сесію проєкта завершено.</summary>
	public const string SessionTerminated = "session.terminated";

	/// <summary>Обліковий запис користувача незворотно видалено.</summary>
	public const string UserDeleted = "user.deleted";

	/// <summary>Нікнейм користувача змінено.</summary>
	public const string UserNicknameChanged = "user.nickname_changed";

	/// <summary>Двоетапну перевірку користувача увімкнено.</summary>
	public const string UserTwoFactorAuthenticationEnabled = "user.two_factor_authentication_enabled";

	/// <summary>Двоетапну перевірку користувача вимкнено.</summary>
	public const string UserTwoFactorAuthenticationDisabled = "user.two_factor_authentication_disabled";
}
