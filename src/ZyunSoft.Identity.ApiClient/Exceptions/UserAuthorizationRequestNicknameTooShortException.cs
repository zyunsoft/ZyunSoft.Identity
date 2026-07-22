using System.Net;

namespace ZyunSoft.Identity.ApiClient.Exceptions;

/// <summary>Нікнейм для адресного запиту авторизації закороткий.</summary>
public sealed class UserAuthorizationRequestNicknameTooShortException()
	: IdentityApiException(HttpStatusCode.BadRequest);
