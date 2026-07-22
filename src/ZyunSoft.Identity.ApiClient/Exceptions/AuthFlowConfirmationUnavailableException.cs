using System.Net;

namespace ZyunSoft.Identity.ApiClient.Exceptions;

/// <summary>Auth flow не можна підтвердити в його поточному стані.</summary>
public sealed class AuthFlowConfirmationUnavailableException()
	: IdentityApiException(HttpStatusCode.Conflict);
