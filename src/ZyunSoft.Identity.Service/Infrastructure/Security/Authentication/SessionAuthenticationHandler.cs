using System.Security.Claims;
using System.Text.Encodings.Web;

using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

using ZyunSoft.Identity.ApiClient.Contracts.Dtos.Session;
using ZyunSoft.Identity.Service.Application.Features.Auth.BySession;
using ZyunSoft.Identity.Service.Contracts.Features.Auth.BySession;

namespace ZyunSoft.Identity.Service.Infrastructure.Security.Authentication;

/// <summary>
/// Authentication handler для session cookies.
/// </summary>
internal sealed class SessionAuthenticationHandler(
	IOptionsMonitor<AuthenticationSchemeOptions> options,
	ILoggerFactory logger,
	UrlEncoder encoder,
	AuthBySessionUseCase authBySessionUseCase,
	IConfiguration configuration)
	: AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
	protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
	{
		SessionCredentialsDto? sessionCredentials = TryGetSessionCredentials(Request);
		if (sessionCredentials is null)
		{
			return AuthenticateResult.NoResult();
		}

		Guid projectExternalId = GetRequiredProjectExternalId();
		AuthBySessionResult authResult = await authBySessionUseCase.ExecuteAsync(
			new AuthBySessionInput(projectExternalId, sessionCredentials),
			Context.RequestAborted);

		if (!authResult.IsAuthenticated || authResult.Project is null)
		{
			return AuthenticateResult.Fail("Session authentication failed.");
		}

		List<Claim> claims =
		[
			new(AuthClaimTypes.SessionId, sessionCredentials.Id.ToString()),
			new(AuthClaimTypes.ProjectName, authResult.Project.Name),
			new(AuthClaimTypes.ProjectDescription, authResult.Project.Description)
		];

		ClaimsIdentity identity = new(claims, SessionAuthenticationDefaults.Scheme);
		ClaimsPrincipal principal = new(identity);
		AuthenticationTicket ticket = new(principal, SessionAuthenticationDefaults.Scheme);

		return AuthenticateResult.Success(ticket);
	}

	protected override Task HandleChallengeAsync(AuthenticationProperties properties)
	{
		Response.Redirect("/auth");
		return Task.CompletedTask;
	}

	protected override Task HandleForbiddenAsync(AuthenticationProperties properties)
	{
		Response.Redirect("/auth");
		return Task.CompletedTask;
	}

	private static SessionCredentialsDto? TryGetSessionCredentials(HttpRequest request)
	{
		if (!request.Cookies.TryGetValue(SessionCookieNames.SessionId, out var sessionIdValue)
			|| !request.Cookies.TryGetValue(SessionCookieNames.SessionSecret, out var sessionSecretValue))
		{
			return null;
		}

		if (!Guid.TryParse(sessionIdValue, out Guid sessionId))
		{
			return null;
		}

		if (string.IsNullOrWhiteSpace(sessionSecretValue))
		{
			return null;
		}

		return new SessionCredentialsDto(sessionId, sessionSecretValue);
	}

	private Guid GetRequiredProjectExternalId()
	{
		var value = configuration[AuthEnvironmentVariableNames.ProjectExternalId];
		if (!Guid.TryParse(value, out Guid projectExternalId))
		{
			throw new InvalidOperationException(
				$"Змінна середовища '{AuthEnvironmentVariableNames.ProjectExternalId}' має містити коректний GUID.");
		}

		return projectExternalId;
	}
}
