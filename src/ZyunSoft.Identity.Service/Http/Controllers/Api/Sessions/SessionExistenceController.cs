using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using ZyunSoft.Identity.ApiClient.Contracts.Constants;
using ZyunSoft.Identity.ApiClient.Contracts.Dtos;
using ZyunSoft.Identity.ApiClient.Contracts.Dtos.Session;
using ZyunSoft.Identity.Service.Features.Session;
using ZyunSoft.Identity.Service.Http.Authentication.Project;

namespace ZyunSoft.Identity.Service.Http.Controllers.Api.Sessions;

/// <summary>Надає проєкту пакетну перевірку його активних сесій.</summary>
[ApiController]
[Authorize(AuthenticationSchemes = ProjectAuthenticationDefaults.Scheme)]
[Route("api/sessions/existence")]
public sealed class SessionExistenceController(SessionRepository sessionRepository) : ControllerBase
{
	private const int MaximumSessionIds = 500;

	/// <summary>Повертає сесії, що досі активні у поточному проєкті.</summary>
	[HttpPost]
	[ProducesResponseType<SessionExistenceDto>(StatusCodes.Status200OK)]
	[ProducesResponseType<IdentityApiErrorDto>(StatusCodes.Status400BadRequest)]
	[ProducesResponseType(StatusCodes.Status401Unauthorized)]
	public async Task<ActionResult<SessionExistenceDto>> FindAsync(
		SessionExistenceRequestDto request,
		CancellationToken cancellationToken)
	{
		if (request.SessionIds is null || request.SessionIds.Count > MaximumSessionIds)
		{
			return BadRequest(new IdentityApiErrorDto(IdentityApiErrorCodes.SessionExistenceRequestInvalid));
		}

		IReadOnlySet<SessionId> existingIds = await sessionRepository.FindExistingActiveIdsByProjectIdAsync(
			[.. request.SessionIds.Distinct().Select(id => new SessionId(id))],
			User.GetAuthenticatedProjectId(),
			cancellationToken);
		return Ok(new SessionExistenceDto([.. existingIds.Select(id => id.Value)]));
	}
}
