using System.Net;

namespace ZyunSoft.Identity.ApiClient.Exceptions;

/// <summary>Код двоетапної автентифікації нечинний.</summary>
public sealed class TwoFactorAuthenticationCodeInvalidException()
	: IdentityApiException(HttpStatusCode.BadRequest);
