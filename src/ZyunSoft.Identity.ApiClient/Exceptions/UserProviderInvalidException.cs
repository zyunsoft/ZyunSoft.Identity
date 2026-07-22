using System.Net;

namespace ZyunSoft.Identity.ApiClient.Exceptions;

/// <summary>Указаний спосіб входу не підтримується Identity.</summary>
public sealed class UserProviderInvalidException()
	: IdentityApiException(HttpStatusCode.BadRequest);
