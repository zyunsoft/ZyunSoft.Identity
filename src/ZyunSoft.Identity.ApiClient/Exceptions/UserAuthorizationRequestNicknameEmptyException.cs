using System.Net;

namespace ZyunSoft.Identity.ApiClient.Exceptions;

/// <summary>Для адресного запиту авторизації не вказано нікнейм.</summary>
public sealed class UserAuthorizationRequestNicknameEmptyException()
	: IdentityApiException(HttpStatusCode.BadRequest);
