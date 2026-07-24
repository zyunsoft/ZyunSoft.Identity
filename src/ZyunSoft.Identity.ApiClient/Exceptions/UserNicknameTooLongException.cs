using System.Net;

namespace ZyunSoft.Identity.ApiClient.Exceptions;

/// <summary>Нікнейм для пошуку користувача задовгий.</summary>
public sealed class UserNicknameTooLongException()
	: IdentityApiException(HttpStatusCode.BadRequest);
