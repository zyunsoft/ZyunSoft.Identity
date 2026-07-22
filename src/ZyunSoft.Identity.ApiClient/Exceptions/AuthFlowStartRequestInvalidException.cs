using System.Net;

namespace ZyunSoft.Identity.ApiClient.Exceptions;

/// <summary>Запит на створення auth flow містить нечинні дані.</summary>
public sealed class AuthFlowStartRequestInvalidException()
	: IdentityApiException(HttpStatusCode.BadRequest);
