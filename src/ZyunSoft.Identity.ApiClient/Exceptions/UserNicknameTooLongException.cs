using System.Net;

namespace ZyunSoft.Identity.ApiClient.Exceptions;

/// <summary>Нікнейм для адресного запиту авторизації задовгий.</summary>
public sealed class UserNicknameTooLongException()
	: IdentityApiException(HttpStatusCode.BadRequest);
