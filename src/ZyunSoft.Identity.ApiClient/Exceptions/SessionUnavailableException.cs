using System.Net;

namespace ZyunSoft.Identity.ApiClient.Exceptions;

/// <summary>Сесію не знайдено, вона не належить проєкту або її секрет нечинний.</summary>
public sealed class SessionUnavailableException()
	: IdentityApiException(HttpStatusCode.NotFound);
