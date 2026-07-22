using System.Net;

namespace ZyunSoft.Identity.ApiClient.Exceptions;

/// <summary>
/// Помилка відповіді Identity API, що містить статус HTTP для обробки клієнтом.
/// </summary>
public class IdentityApiException(HttpStatusCode statusCode)
	: HttpRequestException($"Identity API returned HTTP {(int)statusCode}.", null, statusCode)
{
}
