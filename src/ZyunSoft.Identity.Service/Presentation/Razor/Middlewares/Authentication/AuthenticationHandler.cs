using System.Security.Claims;
using System.Text.Encodings.Web;

using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

using ZyunSoft.Identity.ApiClient.Contracts.Dtos.Session;
using ZyunSoft.Identity.Service.Application.Services;
using ZyunSoft.Identity.Service.Domain.Project;
using ZyunSoft.Identity.Service.Domain.Session;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.ProjectExternalId;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.SessionId;
using ZyunSoft.Identity.Service.Infrastructure.Configuration.Authentication;
using ZyunSoft.Identity.Service.Presentation.Razor.Constants;

namespace ZyunSoft.Identity.Service.Presentation.Razor.Middlewares.Authentication;

/// <summary>
/// Authentication handler для auth cookies.
/// </summary>
internal sealed class AuthenticationHandler(
	IOptionsMonitor<AuthenticationSchemeOptions> options,
	ILoggerFactory logger,
	UrlEncoder encoder,
	ProjectRepository projectRepository,
	SessionRepository sessionRepository,
	IFingerprintService fingerprintService,
	IOptions<AuthenticationEnvironmentOptions> authenticationEnvironmentOptions)
	: AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
	private const string AuthenticationClaimSessionId = "session_id";

	protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
	{
		SessionCredentialsDto? sessionCredentials = TryGetSessionCredentials(Request);
		if (sessionCredentials is null)
		{
			return AuthenticateResult.NoResult();
		}

		Guid projectExternalId = authenticationEnvironmentOptions.Value.ProjectExternalId;
		ProjectExternalId projectExternalIdValue = new(projectExternalId);
		Project? project = await projectRepository.FindByExternalIdAsync(
			projectExternalIdValue,
			Context.RequestAborted);
		if (project is null)
		{
			return AuthenticateResult.Fail("Session authentication failed.");
		}

		var fingerprint = fingerprintService.Create(sessionCredentials.Secret);
		SessionId sessionId = new(sessionCredentials.Id);
		Session? session = await sessionRepository.FindByIdAsync(
			sessionId,
			Context.RequestAborted);
		if (session is null || !session.CanAuthenticateFor(project.Id, fingerprint))
		{
			return AuthenticateResult.Fail("Session authentication failed.");
		}

		List<Claim> claims =
		[
			new(AuthenticationClaimSessionId, sessionCredentials.Id.ToString())
		];

		ClaimsIdentity identity = new(claims, AuthenticationDefaults.Scheme);
		ClaimsPrincipal principal = new(identity);
		AuthenticationTicket ticket = new(principal, AuthenticationDefaults.Scheme);

		return AuthenticateResult.Success(ticket);
	}

	protected override Task HandleChallengeAsync(AuthenticationProperties properties)
	{
		return RedirectToAuthPage();
	}

	protected override Task HandleForbiddenAsync(AuthenticationProperties properties)
	{
		return RedirectToAuthPage();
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

	private Task RedirectToAuthPage()
	{
		Response.Redirect("/auth");
		return Task.CompletedTask;
	}
}
