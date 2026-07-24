using System.Net;

namespace ZyunSoft.Identity.ApiClient.Exceptions;

/// <summary>Нікнейм для пошуку користувача закороткий.</summary>
public sealed class UserNicknameTooShortException()
	: IdentityApiException(HttpStatusCode.BadRequest);
