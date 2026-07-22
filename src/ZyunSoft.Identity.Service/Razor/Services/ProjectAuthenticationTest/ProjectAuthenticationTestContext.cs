using System.Diagnostics.CodeAnalysis;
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
	private const string CredentialsCookieName = "zyun.identity.project-authentication-test-credentials";
	private const string ProjectSecretCookieName = "zyun.identity.project-authentication-test-project-secret";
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
		HttpResponse? response = httpContextAccessor.HttpContext?.Response;
		response?.Cookies.Delete(CookieName, Options());
		response?.Cookies.Delete(ProjectSecretCookieName, Options());
	}

	internal void SetProjectSecret(string secret)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(secret);
		HttpContext context = httpContextAccessor.HttpContext
			?? throw new InvalidOperationException("HTTP context is not available.");
		context.Response.Cookies.Append(ProjectSecretCookieName, protector.Protect(secret), Options());
	}

	internal bool TryGetProjectSecret([NotNullWhen(true)] out string? secret)
	{
		secret = null;
		HttpContext? context = httpContextAccessor.HttpContext;
		if (context is null || !context.Request.Cookies.TryGetValue(ProjectSecretCookieName, out var protectedValue))
		{
			return false;
		}

		try
		{
			secret = protector.Unprotect(protectedValue);
			return !string.IsNullOrWhiteSpace(secret);
		}
		catch (CryptographicException)
		{
			return false;
		}
	}

	internal void SetCredentials(ProjectId projectId, Guid sessionId, string projectSecret, string sessionSecret)
	{
		ArgumentNullException.ThrowIfNull(projectId);
		ArgumentException.ThrowIfNullOrWhiteSpace(projectSecret);
		ArgumentException.ThrowIfNullOrWhiteSpace(sessionSecret);
		HttpContext context = httpContextAccessor.HttpContext
			?? throw new InvalidOperationException("HTTP context is not available.");
		var value = protector.Protect($"{projectId.Value}.{sessionId:D}.{projectSecret}.{sessionSecret}");
		context.Response.Cookies.Append(CredentialsCookieName, value, Options());
	}

	internal bool TryGetCredentials(ProjectId projectId, out TestSessionCredentials? credentials)
	{
		ArgumentNullException.ThrowIfNull(projectId);
		credentials = null;
		HttpContext? context = httpContextAccessor.HttpContext;
		if (context is null || !context.Request.Cookies.TryGetValue(CredentialsCookieName, out var protectedValue))
		{
			return false;
		}

		try
		{
			var parts = protector.Unprotect(protectedValue).Split('.', 4, StringSplitOptions.None);
			if (parts.Length != 4 || !long.TryParse(parts[0], out var storedProjectId) || !Guid.TryParse(parts[1], out Guid sessionId)
				|| storedProjectId != projectId.Value)
			{
				return false;
			}

			credentials = new(sessionId.ToString("D"), parts[2], parts[3]);
			return true;
		}
		catch (CryptographicException)
		{
			return false;
		}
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

internal sealed record TestSessionCredentials(string SessionId, string ProjectSecret, string SessionSecret);
