using System.Net;

namespace ZyunSoft.Identity.ApiClient.Exceptions;

/// <summary>Нікнейм для адресного запиту авторизації задовгий.</summary>
public sealed class UserAuthorizationRequestNicknameTooLongException()
	: IdentityApiException(HttpStatusCode.BadRequest);
