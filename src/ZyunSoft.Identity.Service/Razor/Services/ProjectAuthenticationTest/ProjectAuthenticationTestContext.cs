using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;
using System.Text.Json;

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
	private const string ProjectDataCookieName = "zyun.identity.project-authentication-test-data";
	private const string LegacyCredentialsCookieName = "zyun.identity.project-authentication-test-credentials";
	private const string LegacyProjectSecretCookieName = "zyun.identity.project-authentication-test-project-secret";
	private const int MaximumProjectEntries = 10;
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
		Set(flow.Id.Value, flow.ProjectId);
	}

	internal void Set(Guid flowId, ProjectId projectId)
	{
		ArgumentNullException.ThrowIfNull(projectId);
		HttpContext context = httpContextAccessor.HttpContext
			?? throw new InvalidOperationException("HTTP context is not available.");
		var value = protector.Protect($"{flowId:D}.{projectId.Value}");
		context.Response.Cookies.Append(CookieName, value, CreateFlowCookieOptions());
	}

	internal void Clear()
	{
		HttpResponse? response = httpContextAccessor.HttpContext?.Response;
		response?.Cookies.Delete(CookieName, CreateFlowCookieOptions());
	}

	/// <summary>Видаляє з браузера збережені дані тестової сесії.</summary>
	internal void ClearCredentials(ProjectId projectId)
	{
		ArgumentNullException.ThrowIfNull(projectId);
		Dictionary<long, ProjectTestData> entries = ReadProjectData();
		if (!entries.TryGetValue(projectId.Value, out ProjectTestData? data))
		{
			return;
		}

		if (string.IsNullOrWhiteSpace(data.ProjectSecret))
		{
			_ = entries.Remove(projectId.Value);
		}
		else
		{
			entries[projectId.Value] = data with { SessionId = null, SessionSecret = null };
		}

		WriteProjectData(entries);
	}

	internal void SetProjectSecret(ProjectId projectId, string secret)
	{
		ArgumentNullException.ThrowIfNull(projectId);
		ArgumentException.ThrowIfNullOrWhiteSpace(secret);
		Dictionary<long, ProjectTestData> entries = ReadProjectData();
		_ = entries.TryGetValue(projectId.Value, out ProjectTestData? data);
		entries[projectId.Value] = (data ?? new(null, null, null, null, null, null)) with { ProjectSecret = secret };
		WriteProjectData(entries);
	}

	internal bool TryGetProjectSecret(ProjectId projectId, [NotNullWhen(true)] out string? secret)
	{
		ArgumentNullException.ThrowIfNull(projectId);
		secret = null;
		return ReadProjectData().TryGetValue(projectId.Value, out ProjectTestData? data)
			&& !string.IsNullOrWhiteSpace(secret = data.ProjectSecret);
	}

	internal void SetCredentials(ProjectId projectId, Guid sessionId, string projectSecret, string sessionSecret)
	{
		ArgumentNullException.ThrowIfNull(projectId);
		ArgumentException.ThrowIfNullOrWhiteSpace(projectSecret);
		ArgumentException.ThrowIfNullOrWhiteSpace(sessionSecret);
		Dictionary<long, ProjectTestData> entries = ReadProjectData();
		_ = entries.TryGetValue(projectId.Value, out ProjectTestData? data);
		entries[projectId.Value] = (data ?? new(null, null, null, null, null, null)) with
		{
			ProjectSecret = projectSecret,
			SessionId = sessionId.ToString("D"),
			SessionSecret = sessionSecret,
			PendingAuthFlowId = null
		};
		WriteProjectData(entries);
	}

	/// <summary>Зберігає сесію, отриману після адресного запиту авторизації, окремо від тестової.</summary>
	internal void SetUserRequestSessionCredentials(ProjectId projectId, Guid sessionId, string projectSecret, string sessionSecret)
	{
		ArgumentNullException.ThrowIfNull(projectId);
		ArgumentException.ThrowIfNullOrWhiteSpace(projectSecret);
		ArgumentException.ThrowIfNullOrWhiteSpace(sessionSecret);
		Dictionary<long, ProjectTestData> entries = ReadProjectData();
		_ = entries.TryGetValue(projectId.Value, out ProjectTestData? data);
		entries[projectId.Value] = (data ?? new(null, null, null, null, null, null)) with
		{
			ProjectSecret = projectSecret,
			UserRequestSessionId = sessionId.ToString("D"),
			UserRequestSessionSecret = sessionSecret,
			PendingAuthFlowId = null
		};
		WriteProjectData(entries);
	}

	/// <summary>Зберігає останній auth flow тесту, для якого ще потрібно отримати сесію.</summary>
	internal void SetPendingAuthFlow(ProjectId projectId, Guid flowId, string projectSecret)
	{
		ArgumentNullException.ThrowIfNull(projectId);
		ArgumentOutOfRangeException.ThrowIfEqual(flowId, Guid.Empty);
		ArgumentException.ThrowIfNullOrWhiteSpace(projectSecret);

		Dictionary<long, ProjectTestData> entries = ReadProjectData();
		_ = entries.TryGetValue(projectId.Value, out ProjectTestData? data);
		entries[projectId.Value] = (data ?? new(null, null, null, null, null, null)) with
		{
			ProjectSecret = projectSecret,
			PendingAuthFlowId = flowId.ToString("D")
		};
		WriteProjectData(entries);
	}

	/// <summary>Повертає останній auth flow тесту, для якого ще не створено сесію.</summary>
	internal bool TryGetPendingAuthFlow(ProjectId projectId, out Guid flowId)
	{
		ArgumentNullException.ThrowIfNull(projectId);
		flowId = default;
		return ReadProjectData().TryGetValue(projectId.Value, out ProjectTestData? data)
			&& Guid.TryParse(data.PendingAuthFlowId, out flowId);
	}

	/// <summary>Очищає збережений auth flow тесту після створення сесії.</summary>
	internal void ClearPendingAuthFlow(ProjectId projectId)
	{
		ArgumentNullException.ThrowIfNull(projectId);
		Dictionary<long, ProjectTestData> entries = ReadProjectData();
		if (!entries.TryGetValue(projectId.Value, out ProjectTestData? data))
		{
			return;
		}

		entries[projectId.Value] = data with { PendingAuthFlowId = null };
		WriteProjectData(entries);
	}

	internal bool TryGetCredentials(ProjectId projectId, out TestSessionCredentials? credentials)
	{
		ArgumentNullException.ThrowIfNull(projectId);
		credentials = null;
		if (!ReadProjectData().TryGetValue(projectId.Value, out ProjectTestData? data)
			|| string.IsNullOrWhiteSpace(data.ProjectSecret)
			|| !Guid.TryParse(data.SessionId, out Guid sessionId)
			|| string.IsNullOrWhiteSpace(data.SessionSecret))
		{
			return false;
		}

		credentials = new(sessionId.ToString("D"), data.ProjectSecret, data.SessionSecret);
		return true;
	}

	private Dictionary<long, ProjectTestData> ReadProjectData()
	{
		HttpContext? context = httpContextAccessor.HttpContext;
		if (context is null || !context.Request.Cookies.TryGetValue(ProjectDataCookieName, out var protectedValue))
		{
			return [];
		}

		try
		{
			return JsonSerializer.Deserialize<Dictionary<long, ProjectTestData>>(protector.Unprotect(protectedValue)) ?? [];
		}
		catch (CryptographicException)
		{
			return [];
		}
		catch (JsonException)
		{
			return [];
		}
	}

	private void WriteProjectData(Dictionary<long, ProjectTestData> entries)
	{
		HttpContext context = httpContextAccessor.HttpContext
			?? throw new InvalidOperationException("HTTP context is not available.");
		while (entries.Count > MaximumProjectEntries)
		{
			_ = entries.Remove(entries.Keys.First());
		}

		context.Response.Cookies.Append(ProjectDataCookieName, protector.Protect(JsonSerializer.Serialize(entries)), CreateCredentialsCookieOptions());
		context.Response.Cookies.Delete(LegacyCredentialsCookieName, CreateCredentialsCookieOptions());
		context.Response.Cookies.Delete(LegacyProjectSecretCookieName, CreateCredentialsCookieOptions());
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

	private static CookieOptions CreateFlowCookieOptions()
	{
		return CreateCookieOptions(TimeSpan.FromMinutes(30));
	}

	private static CookieOptions CreateCredentialsCookieOptions()
	{
		return CreateCookieOptions(TimeSpan.FromDays(31));
	}

	private static CookieOptions CreateCookieOptions(TimeSpan maxAge)
	{
		return new()
		{
			HttpOnly = true,
			IsEssential = true,
			MaxAge = maxAge,
			Path = "/",
			SameSite = SameSiteMode.Lax,
			Secure = true
		};
	}
}

internal sealed record TestSessionCredentials(string SessionId, string ProjectSecret, string SessionSecret);

internal sealed record ProjectTestData(
	string? ProjectSecret,
	string? SessionId,
	string? SessionSecret,
	string? PendingAuthFlowId,
	string? UserRequestSessionId,
	string? UserRequestSessionSecret);
