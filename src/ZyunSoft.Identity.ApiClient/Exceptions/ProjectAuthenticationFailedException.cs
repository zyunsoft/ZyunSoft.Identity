using System.Net;

namespace ZyunSoft.Identity.ApiClient.Exceptions;

/// <summary>Credentials проєкта не пройшли автентифікацію в Identity API.</summary>
public sealed class ProjectAuthenticationFailedException()
	: IdentityApiException(HttpStatusCode.Unauthorized);
