using ZyunSoft.Identity.ApiClient.Contracts.Dtos.Session;
using ZyunSoft.Identity.Service.Razor.Constants;

namespace ZyunSoft.Identity.Service.Razor.Middlewares.Authentication;

/// <summary>
/// Зберігає credentials браузерної сесії Identity в захищеній cookie.
/// </summary>
internal static class SessionAuthenticationCookie
{
	private static readonly TimeSpan DefaultLifetime = TimeSpan.FromDays(31);
	/// <summary>Читає credentials сесії з HTTP-запиту.</summary>
	public static SessionCredentialsDto? TryGet(HttpRequest request)
	{
		ArgumentNullException.ThrowIfNull(request);
		if (!request.Cookies.TryGetValue(AuthenticationCookieNames.Session, out var value)
			|| !SessionCookie.TryParse(value, out Guid sessionId, out var secret))
		{
			return null;
		}

		return new SessionCredentialsDto(sessionId, secret);
	}

	/// <summary>Встановлює cookie для новоствореної сесії.</summary>
	public static void Set(HttpResponse response, Guid sessionId, string secret, DateTimeOffset? expiresAt = null)
	{
		ArgumentNullException.ThrowIfNull(response);
		ArgumentException.ThrowIfNullOrWhiteSpace(secret);
		response.Cookies.Append(
			AuthenticationCookieNames.Session,
			SessionCookie.Create(sessionId, secret),
			Options(expiresAt ?? DateTimeOffset.UtcNow.Add(DefaultLifetime)));
	}

	/// <summary>Видаляє browser-cookie сесії Identity.</summary>
	/// <param name="response">HTTP-відповідь.</param>
	public static void Delete(HttpResponse response)
	{
		ArgumentNullException.ThrowIfNull(response);
		response.Cookies.Delete(AuthenticationCookieNames.Session, Options());
	}

	private static CookieOptions Options(DateTimeOffset? expiresAt = null)
	{
		return new()
		{
			HttpOnly = true,
			IsEssential = true,
			Path = "/",
			SameSite = SameSiteMode.Lax,
			Secure = true,
			Expires = expiresAt
		};
	}
}
