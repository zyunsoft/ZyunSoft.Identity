using System.Net;

namespace ZyunSoft.Identity.ApiClient.Exceptions;

/// <summary>Адресний запит авторизації містить нечинні дані.</summary>
public sealed class UserAuthorizationRequestInvalidException()
	: IdentityApiException(HttpStatusCode.BadRequest);
