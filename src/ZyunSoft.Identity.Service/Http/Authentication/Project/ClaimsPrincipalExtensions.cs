using System.Globalization;
using System.Security.Claims;

using ZyunSoft.Identity.Service.Features.Project;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;

namespace ZyunSoft.Identity.Service.Http.Authentication.Project;

/// <summary>Доповнення для читання claims автентифікованого цільового проєкта.</summary>
internal static class ClaimsPrincipalExtensions
{
	internal static ProjectId GetAuthenticatedProjectId(this ClaimsPrincipal principal)
	{
		ArgumentNullException.ThrowIfNull(principal);
		var value = principal.FindFirst(ProjectAuthenticationClaimNames.Id)?.Value
			?? throw new InvalidOperationException("Authenticated project identifier claim is missing.");
		return new ProjectId(long.Parse(value, CultureInfo.InvariantCulture));
	}

	internal static ProjectExternalId GetAuthenticatedProjectExternalId(this ClaimsPrincipal principal)
	{
		ArgumentNullException.ThrowIfNull(principal);
		var value = principal.FindFirst(ProjectAuthenticationClaimNames.ExternalId)?.Value
			?? throw new InvalidOperationException("Authenticated project external identifier claim is missing.");
		return new ProjectExternalId(Guid.Parse(value));
	}
}
