using System.Security.Cryptography;

using Microsoft.AspNetCore.DataProtection;

using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;

using AuthFlowAggregate = ZyunSoft.Identity.Service.Features.AuthFlow.AuthFlow;

namespace ZyunSoft.Identity.Service.Razor.Services.ProjectAuthenticationTest;

/// <summary>Зберігає короткочасний дозвіл браузера завершити тест авторизації проєкта.</summary>
public sealed class ProjectAuthenticationTestContext(
	IDataProtectionProvider dataProtectionProvider,
	IHttpContextAccessor httpContextAccessor)
{
	private const string CookieName = "zyun.identity.project-authentication-test";
	private readonly IDataProtector protector = dataProtectionProvider.CreateProtector("ProjectAuthenticationTestContext.v1");

	internal bool HasAccess(AuthFlowAggregate flow)
	{
		ArgumentNullException.ThrowIfNull(flow);
		return TryGet(out Guid flowId, out ProjectId? projectId)
			&& flow.Id.Value == flowId
			&& flow.ProjectId == projectId;
	}

	internal void Set(AuthFlowAggregate flow)
	{
		ArgumentNullException.ThrowIfNull(flow);
		HttpContext context = httpContextAccessor.HttpContext
			?? throw new InvalidOperationException("HTTP context is not available.");
		var value = protector.Protect($"{flow.Id.Value:D}.{flow.ProjectId.Value}");
		context.Response.Cookies.Append(CookieName, value, Options());
	}

	internal void Clear()
	{
		httpContextAccessor.HttpContext?.Response.Cookies.Delete(CookieName, Options());
	}

	private bool TryGet(out Guid flowId, out ProjectId? projectId)
	{
		flowId = default;
		projectId = null;
		HttpContext? context = httpContextAccessor.HttpContext;
		if (context is null || !context.Request.Cookies.TryGetValue(CookieName, out var protectedValue))
		{
			return false;
		}

		try
		{
			var parts = protector.Unprotect(protectedValue).Split('.', 2, StringSplitOptions.None);
			if (parts.Length != 2
				|| !Guid.TryParse(parts[0], out flowId)
				|| !long.TryParse(parts[1], out var projectIdValue))
			{
				return false;
			}

			projectId = new ProjectId(projectIdValue);
			return true;
		}
		catch (CryptographicException)
		{
			return false;
		}
	}

	private static CookieOptions Options()
	{
		return new()
		{
			HttpOnly = true,
			IsEssential = true,
			MaxAge = TimeSpan.FromMinutes(30),
			Path = "/",
			SameSite = SameSiteMode.Lax,
			Secure = true
		};
	}
}
