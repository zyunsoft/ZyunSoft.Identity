using System.Net;

namespace ZyunSoft.Identity.ApiClient.Exceptions;

/// <summary>Користувача з указаним зовнішнім UUID не знайдено.</summary>
public sealed class UserAuthorizationRequestTargetUnavailableException()
	: IdentityApiException(HttpStatusCode.NotFound);
