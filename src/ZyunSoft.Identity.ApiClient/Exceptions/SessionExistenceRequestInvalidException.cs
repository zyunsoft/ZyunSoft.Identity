using System.Net;

namespace ZyunSoft.Identity.ApiClient.Exceptions;

/// <summary>Запит пакетної перевірки сесій має нечинні дані.</summary>
public sealed class SessionExistenceRequestInvalidException()
	: IdentityApiException(HttpStatusCode.BadRequest);
