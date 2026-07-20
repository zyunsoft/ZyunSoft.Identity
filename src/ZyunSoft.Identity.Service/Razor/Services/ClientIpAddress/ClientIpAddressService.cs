using System.Net;

using Microsoft.Extensions.Primitives;

using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.IpAddress;

namespace ZyunSoft.Identity.Service.Razor.Services.ClientIpAddress;

/// <summary>
/// Визначає IP-адресу клієнта для HTTP-запитів.
/// </summary>
public sealed class ClientIpAddressService(IHttpContextAccessor httpContextAccessor)
{
	private const string CloudflareConnectingIpHeader = "CF-Connecting-IP";
	private const string TrueClientIpHeader = "True-Client-IP";
	private const string XForwardedForHeader = "X-Forwarded-For";

	/// <summary>
	/// Повертає IP-адресу поточного клієнта.
	/// </summary>
	/// <returns>IP-адреса клієнта.</returns>
	public IpAddress GetCurrentIpAddress()
	{
		HttpContext? context = httpContextAccessor.HttpContext;
		if (context is null)
		{
			return new IpAddress(IPAddress.Loopback);
		}

		if (TryGetHeaderIp(context, CloudflareConnectingIpHeader, out var cloudflareIp))
		{
			return new IpAddress(cloudflareIp!);
		}

		if (TryGetHeaderIp(context, TrueClientIpHeader, out var trueClientIp))
		{
			return new IpAddress(trueClientIp!);
		}

		if (TryGetHeaderIp(context, XForwardedForHeader, out var forwardedForIp))
		{
			return new IpAddress(forwardedForIp!);
		}

		return new IpAddress(context.Connection.RemoteIpAddress ?? IPAddress.Loopback);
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
