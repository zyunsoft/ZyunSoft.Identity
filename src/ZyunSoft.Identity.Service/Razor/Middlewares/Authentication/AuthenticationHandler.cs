using System.Globalization;
using System.Security.Claims;
using System.Text.Encodings.Web;

using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

using ZyunSoft.Identity.ApiClient.Contracts.Dtos.Session;
using ZyunSoft.Identity.Service.Features.Project;
using ZyunSoft.Identity.Service.Features.Session;
using ZyunSoft.Identity.Service.Features.Session.Renewal;
using ZyunSoft.Identity.Service.Features.User;
using ZyunSoft.Identity.Service.Platform.Cryptography;
using ZyunSoft.Identity.Service.Razor.Configuration.Authentication;
using ZyunSoft.Identity.Service.Razor.Constants;

namespace ZyunSoft.Identity.Service.Razor.Middlewares.Authentication;

/// <summary>
/// Authentication handler для auth cookies.
/// </summary>
internal sealed class AuthenticationHandler(
	IOptionsMonitor<AuthenticationSchemeOptions> options,
	ILoggerFactory logger,
	UrlEncoder encoder,
	ProjectRepository projectRepository,
	SessionRepository sessionRepository,
	UserRepository userRepository,
	RenewSession renewSession,
	IOptions<AuthenticationEnvironmentOptions> authenticationEnvironmentOptions)
	: AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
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

		var secretHash = SecretHasher.Hash(sessionCredentials.Secret);
		SessionId sessionId = new(sessionCredentials.Id);
		Session? session = await sessionRepository.FindByIdAsync(
			sessionId,
			Context.RequestAborted);
		if (session is null || !session.CanAuthenticateFor(project.Id, secretHash))
		{
			return AuthenticateResult.Fail("Session authentication failed.");
		}

		_ = await renewSession.ExecuteAsync(session, Context.RequestAborted);
		User? user = await userRepository.FindByIdAsync(session.Data.UserId, Context.RequestAborted);
		if (user is null)
		{
			return AuthenticateResult.Fail("Session authentication failed.");
		}

		List<Claim> claims =
		[
			new(AuthenticationClaimNames.SessionId, sessionCredentials.Id.ToString()),
			new(AuthenticationClaimNames.UserId, session.Data.UserId.Value.ToString(CultureInfo.InvariantCulture))
		];

		if (user.Data.Permissions.CanManageProjects())
		{
			claims.Add(new Claim(AuthenticationClaimNames.ManageProjects, bool.TrueString));
		}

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
		Response.StatusCode = StatusCodes.Status403Forbidden;
		return Task.CompletedTask;
	}

	private static SessionCredentialsDto? TryGetSessionCredentials(HttpRequest request)
	{
		if (!request.Cookies.TryGetValue(AuthenticationCookieNames.Session, out var sessionCookieValue)
			|| !SessionCookie.TryParse(sessionCookieValue, out Guid sessionId, out var sessionSecret))
		{
			return null;
		}

		return new SessionCredentialsDto(sessionId, sessionSecret);
	}

	private Task RedirectToAuthPage()
	{
		if (string.Equals(Request.Headers["HX-Request"].ToString(), "true", StringComparison.OrdinalIgnoreCase))
		{
			Response.Headers["HX-Redirect"] = "/auth";
			Response.StatusCode = StatusCodes.Status200OK;
			return Task.CompletedTask;
		}

		Response.Redirect("/auth");
		return Task.CompletedTask;
	}
}
