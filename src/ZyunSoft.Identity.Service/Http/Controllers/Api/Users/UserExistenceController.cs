using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using ZyunSoft.Identity.ApiClient.Contracts.Dtos.User;
using ZyunSoft.Identity.Service.Features.User;
using ZyunSoft.Identity.Service.Http.Authentication.Project;

namespace ZyunSoft.Identity.Service.Http.Controllers.Api.Users;

/// <summary>Надає цільовому проєкту пакетну перевірку існування користувачів.</summary>
[ApiController]
[Authorize(AuthenticationSchemes = ProjectAuthenticationDefaults.Scheme)]
[Route("api/users/existence")]
public sealed class UserExistenceController(UserRepository userRepository) : ControllerBase
{
	private const int MaximumExternalIds = 500;

	/// <summary>Повертає UUID користувачів, які досі існують в Identity.</summary>
	[HttpPost]
	[ProducesResponseType<UserExistenceDto>(StatusCodes.Status200OK)]
	[ProducesResponseType(StatusCodes.Status400BadRequest)]
	[ProducesResponseType(StatusCodes.Status401Unauthorized)]
	public async Task<ActionResult<UserExistenceDto>> FindAsync(
		UserExistenceRequestDto request,
		CancellationToken cancellationToken)
	{
		if (request.ExternalIds is null || request.ExternalIds.Count > MaximumExternalIds)
		{
			return BadRequest();
		}

		IReadOnlySet<UserExternalId> existingExternalIds = await userRepository.FindExistingExternalIdsAsync(
			[.. request.ExternalIds.Distinct().Select(externalId => new UserExternalId(externalId))],
			cancellationToken);
		return Ok(new UserExistenceDto([.. existingExternalIds.Select(externalId => externalId.Value)]));
	}
}
