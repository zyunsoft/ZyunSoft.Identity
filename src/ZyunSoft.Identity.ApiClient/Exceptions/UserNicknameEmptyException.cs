using System.Net;

namespace ZyunSoft.Identity.ApiClient.Exceptions;

/// <summary>Не вказано нікнейм для пошуку користувача.</summary>
public sealed class UserNicknameEmptyException()
	: IdentityApiException(HttpStatusCode.BadRequest);
