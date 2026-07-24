using System.Net;

namespace ZyunSoft.Identity.ApiClient.Exceptions;

/// <summary>Нікнейм для адресного запиту авторизації містить недопустимі символи.</summary>
public sealed class UserNicknameInvalidCharactersException()
	: IdentityApiException(HttpStatusCode.BadRequest);
