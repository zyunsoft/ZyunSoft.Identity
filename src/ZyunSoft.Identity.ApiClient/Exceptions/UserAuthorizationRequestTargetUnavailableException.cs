using System.Net;

namespace ZyunSoft.Identity.ApiClient.Exceptions;

/// <summary>Користувача, якому адресовано запит авторизації, не знайдено.</summary>
public sealed class UserAuthorizationRequestTargetUnavailableException()
	: IdentityApiException(HttpStatusCode.NotFound);
