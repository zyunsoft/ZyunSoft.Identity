using System.Net;

namespace ZyunSoft.Identity.ApiClient.Exceptions;

/// <summary>Проєкт, який створює адресний запит авторизації, більше недоступний.</summary>
public sealed class UserAuthorizationRequestProjectUnavailableException()
	: IdentityApiException(HttpStatusCode.NotFound);
