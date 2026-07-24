using System.Net;

namespace ZyunSoft.Identity.ApiClient.Exceptions;

/// <summary>З поточного стану auth flow неможливо створити сесію проєкта.</summary>
public sealed class AuthFlowSessionCreationUnavailableException()
	: IdentityApiException(HttpStatusCode.Conflict);
