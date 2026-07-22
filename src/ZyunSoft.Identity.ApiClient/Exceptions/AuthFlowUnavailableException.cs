using System.Net;

namespace ZyunSoft.Identity.ApiClient.Exceptions;

/// <summary>Auth flow не знайдено або строк його дії минув.</summary>
public sealed class AuthFlowUnavailableException()
	: IdentityApiException(HttpStatusCode.NotFound);
