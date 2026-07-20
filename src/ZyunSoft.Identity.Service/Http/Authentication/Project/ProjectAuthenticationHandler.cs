using System.Globalization;
using System.Security.Claims;
using System.Text.Encodings.Web;

using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

using ZyunSoft.Identity.ApiClient.Contracts.Constants;
using ZyunSoft.Identity.Service.Features.Project;
using ZyunSoft.Identity.Service.Platform.Cryptography.Hashing;

using ProjectAggregate = ZyunSoft.Identity.Service.Features.Project.Project;

namespace ZyunSoft.Identity.Service.Http.Authentication.Project;

/// <summary>Автентифікує цільовий проєкт за зовнішнім ідентифікатором і секретом із заголовків.</summary>
internal sealed class ProjectAuthenticationHandler(
	IOptionsMonitor<AuthenticationSchemeOptions> options,
	ILoggerFactory logger,
	UrlEncoder encoder,
	ProjectRepository projectRepository,
	ISecretHasher secretHasher) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
	/// <inheritdoc />
	protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
	{
		var externalIdValue = Request.Headers[ProjectAuthenticationHeaderNames.ProjectExternalId].FirstOrDefault();
		var secret = Request.Headers[ProjectAuthenticationHeaderNames.ProjectSecret].FirstOrDefault();
		if (!Guid.TryParse(externalIdValue, out Guid externalId) || string.IsNullOrWhiteSpace(secret))
		{
			return AuthenticateResult.NoResult();
		}

		ProjectAggregate? project = await projectRepository.FindByExternalIdAsync(
			new ProjectExternalId(externalId),
			Context.RequestAborted);
		if (project is null || !project.Data.SecretHash.Matches(secretHasher.Hash(secret)))
		{
			return AuthenticateResult.Fail("Project authentication failed.");
		}

		List<Claim> claims =
		[
			new(ProjectAuthenticationClaimNames.Id, project.Id.Value.ToString(CultureInfo.InvariantCulture)),
			new(ProjectAuthenticationClaimNames.ExternalId, project.Data.ExternalId.Value.ToString("D"))
		];
		ClaimsIdentity identity = new(claims, ProjectAuthenticationDefaults.Scheme);
		ClaimsPrincipal principal = new(identity);
		AuthenticationTicket ticket = new(principal, ProjectAuthenticationDefaults.Scheme);
		return AuthenticateResult.Success(ticket);
	}
}
