namespace ZyunSoft.Identity.Service.Features.User.Notifications;

/// <summary>Тип користувацького сповіщення.</summary>
public enum UserNotificationType : long
{
	/// <summary>Створено нову сесію.</summary>
	SessionCreated = 1,

	/// <summary>До облікового запису прив'язано спосіб входу.</summary>
	ProviderLinked = 2,

	/// <summary>Від облікового запису відв'язано спосіб входу.</summary>
	ProviderUnlinked = 3,

	/// <summary>Надійшов адресний запит на авторизацію.</summary>
	AuthorizationRequestReceived = 4
}
