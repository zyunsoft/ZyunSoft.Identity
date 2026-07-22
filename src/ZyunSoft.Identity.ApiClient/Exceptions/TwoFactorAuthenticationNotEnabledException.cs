using System.Net;

namespace ZyunSoft.Identity.ApiClient.Exceptions;

/// <summary>Для користувача сесії не увімкнено двоетапну автентифікацію.</summary>
public sealed class TwoFactorAuthenticationNotEnabledException()
	: IdentityApiException(HttpStatusCode.Conflict);
