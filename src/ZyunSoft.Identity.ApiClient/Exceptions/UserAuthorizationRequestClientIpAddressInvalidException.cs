using System.Net;

namespace ZyunSoft.Identity.ApiClient.Exceptions;

/// <summary>IP-адреса для адресного запиту авторизації має нечинний формат.</summary>
public sealed class UserAuthorizationRequestClientIpAddressInvalidException()
	: IdentityApiException(HttpStatusCode.BadRequest);
