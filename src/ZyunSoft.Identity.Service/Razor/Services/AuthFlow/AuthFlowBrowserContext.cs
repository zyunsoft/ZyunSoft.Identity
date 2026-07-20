using AuthFlowAggregate = ZyunSoft.Identity.Service.Features.AuthFlow.AuthFlow;

namespace ZyunSoft.Identity.Service.Razor.Services.AuthFlow;

/// <summary>Прив'язує auth flow до конкретного браузера через захищену cookie.</summary>
public sealed class AuthFlowBrowserContext(IHttpContextAccessor httpContextAccessor)
{
	private const string CookieName = "zyun.identity.auth-flow";

	internal bool HasAccess(AuthFlowAggregate flow)
	{
		ArgumentNullException.ThrowIfNull(flow);
		return TryGetCredentials(out Guid flowId, out var secret)
			&& flow.Id.Value == flowId && secret is not null && flow.Secret.Matches(secret);
	}

	internal bool TryGetCredentials(out Guid flowId, out string? secret)
	{
		flowId = default;
		secret = null;
		HttpContext? context = httpContextAccessor.HttpContext;
		if (context is null || !context.Request.Cookies.TryGetValue(CookieName, out var value))
		{
			return false;
		}

		var parts = value.Split('.', 2, StringSplitOptions.None);
		if (parts.Length != 2 || !Guid.TryParse(parts[0], out flowId) || string.IsNullOrWhiteSpace(parts[1]))
		{
			return false;
		}

		secret = parts[1];
		return true;
	}

	internal void Set(AuthFlowAggregate flow)
	{
		ArgumentNullException.ThrowIfNull(flow);
		HttpContext context = httpContextAccessor.HttpContext ?? throw new InvalidOperationException("HTTP context is not available.");
		context.Response.Cookies.Append(CookieName, $"{flow.Id.Value:D}.{flow.Secret.Value}", Options());
	}

	internal void Clear()
	{
		httpContextAccessor.HttpContext?.Response.Cookies.Delete(CookieName, Options());
	}

	private static CookieOptions Options()
	{
		return new()
		{
			HttpOnly = true,
			IsEssential = true,
			Path = "/",
			SameSite = SameSiteMode.Lax,
			Secure = true
		};
	}
}
