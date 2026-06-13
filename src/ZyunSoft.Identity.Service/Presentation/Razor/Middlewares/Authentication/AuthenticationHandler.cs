using System.Security.Claims;
using System.Text.Encodings.Web;

using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

using ZyunSoft.Identity.ApiClient.Contracts.Dtos.Session;
using ZyunSoft.Identity.Service.Application.Features.Auth.BySession;
using ZyunSoft.Identity.Service.Contracts.Features.Auth.BySession;
using ZyunSoft.Identity.Service.Presentation.Razor.Constants;

namespace ZyunSoft.Identity.Service.Presentation.Razor.Middlewares.Authentication;

/// <summary>
/// Authentication handler для auth cookies.
/// </summary>
internal sealed class AuthenticationHandler(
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
			new(AuthenticationClaimTypes.SessionId, sessionCredentials.Id.ToString()),
			new(AuthenticationClaimTypes.ProjectName, authResult.Project.Name),
			new(AuthenticationClaimTypes.ProjectDescription, authResult.Project.Description)
		];

		ClaimsIdentity identity = new(claims, AuthenticationDefaults.Scheme);
		ClaimsPrincipal principal = new(identity);
		AuthenticationTicket ticket = new(principal, AuthenticationDefaults.Scheme);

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
		if (!request.Cookies.TryGetValue(AuthenticationCookieNames.SessionId, out var sessionIdValue)
			|| !request.Cookies.TryGetValue(AuthenticationCookieNames.SessionSecret, out var sessionSecretValue))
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
		var value = configuration[AuthenticationEnvironmentVariableNames.ProjectExternalId];
		if (!Guid.TryParse(value, out Guid projectExternalId))
		{
			throw new InvalidOperationException(
				$"Змінна середовища '{AuthenticationEnvironmentVariableNames.ProjectExternalId}' має містити коректний GUID.");
		}

		return projectExternalId;
	}
}
