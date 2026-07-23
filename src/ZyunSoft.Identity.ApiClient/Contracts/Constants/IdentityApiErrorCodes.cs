namespace ZyunSoft.Identity.ApiClient.Contracts.Constants;

/// <summary>Стабільні коди помилок Identity API.</summary>
public static class IdentityApiErrorCodes
{
	/// <summary>IP-адреса клієнта має нечинний формат.</summary>
	public const string ClientIpAddressInvalid = "client-ip-address-invalid";

	/// <summary>Нікнейм не вказано.</summary>
	public const string NicknameEmpty = "nickname-empty";

	/// <summary>Нікнейм закороткий.</summary>
	public const string NicknameTooShort = "nickname-too-short";

	/// <summary>Нікнейм задовгий.</summary>
	public const string NicknameTooLong = "nickname-too-long";

	/// <summary>Нікнейм містить недопустимі символи.</summary>
	public const string NicknameInvalidCharacters = "nickname-invalid-characters";

	/// <summary>Спосіб входу не підтримується.</summary>
	public const string ProviderInvalid = "provider-invalid";

	/// <summary>Цільового користувача не знайдено.</summary>
	public const string UserAuthorizationRequestTargetUnavailable = "user-authorization-request-target-unavailable";

	/// <summary>Проєкт, який створює адресний запит, більше недоступний.</summary>
	public const string UserAuthorizationRequestProjectUnavailable = "user-authorization-request-project-unavailable";

	/// <summary>Запит авторизації має нечинні дані, для яких немає окремого коду.</summary>
	public const string UserAuthorizationRequestInvalid = "user-authorization-request-invalid";

	/// <summary>Запит пакетної перевірки сесій має нечинні дані.</summary>
	public const string SessionExistenceRequestInvalid = "session-existence-request-invalid";
}
