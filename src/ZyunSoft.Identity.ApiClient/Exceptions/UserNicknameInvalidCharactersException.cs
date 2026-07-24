using System.Net;

namespace ZyunSoft.Identity.ApiClient.Exceptions;

/// <summary>Нікнейм для пошуку користувача містить недопустимі символи.</summary>
public sealed class UserNicknameInvalidCharactersException()
	: IdentityApiException(HttpStatusCode.BadRequest);
