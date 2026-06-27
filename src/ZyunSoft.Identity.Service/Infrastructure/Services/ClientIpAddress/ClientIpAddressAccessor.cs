using System.Net;

using Microsoft.Extensions.Primitives;

using ZyunSoft.Identity.Service.Application.Services;

namespace ZyunSoft.Identity.Service.Infrastructure.Services.ClientIpAddress;

/// <summary>
/// Визначає IP-адресу клієнта для HTTP-запитів.
/// </summary>
public sealed class ClientIpAddressAccessor(IHttpContextAccessor httpContextAccessor) : IClientIpAddressAccessor
{
	private const string CloudflareConnectingIpHeader = "CF-Connecting-IP";
	private const string TrueClientIpHeader = "True-Client-IP";
	private const string XForwardedForHeader = "X-Forwarded-For";

	/// <inheritdoc />
	public string? GetCurrentIpAddress()
	{
		HttpContext? context = httpContextAccessor.HttpContext;
		if (context is null)
		{
			return null;
		}

		if (TryGetHeaderIp(context, CloudflareConnectingIpHeader, out var cloudflareIp))
		{
			return cloudflareIp;
		}

		if (TryGetHeaderIp(context, TrueClientIpHeader, out var trueClientIp))
		{
			return trueClientIp;
		}

		if (TryGetHeaderIp(context, XForwardedForHeader, out var forwardedForIp))
		{
			return forwardedForIp;
		}

		return context.Connection.RemoteIpAddress?.ToString() ?? IPAddress.Loopback.ToString();
	}

	private static bool TryGetHeaderIp(HttpContext context, string headerName, out string? ipAddress)
	{
		ipAddress = null;

		if (!context.Request.Headers.TryGetValue(headerName, out StringValues values))
		{
			return false;
		}

		foreach (var rawValue in values)
		{
			if (string.IsNullOrWhiteSpace(rawValue))
			{
				continue;
			}

			var candidate = headerName == XForwardedForHeader
				? rawValue.Split(',')[0].Trim()
				: rawValue.Trim();

			if (IPAddress.TryParse(candidate, out _))
			{
				ipAddress = candidate;
				return true;
			}
		}

		return false;
	}
}
