using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using ZyunSoft.Identity.ApiClient.Contracts.Dtos.User;
using ZyunSoft.Identity.Service.Features.User;
using ZyunSoft.Identity.Service.Http.Authentication.Project;

namespace ZyunSoft.Identity.Service.Http.Controllers.Api.Users;

/// <summary>Надає цільовому проєкту користувача за зовнішнім UUID.</summary>
[ApiController]
[Authorize(AuthenticationSchemes = ProjectAuthenticationDefaults.Scheme)]
[Route("api/users")]
public sealed class UserByExternalIdController(UserRepository userRepository) : ControllerBase
{
	/// <summary>Повертає користувача за його зовнішнім UUID.</summary>
	[HttpGet("{externalId:guid}")]
	[ProducesResponseType<UserDto>(StatusCodes.Status200OK)]
	[ProducesResponseType(StatusCodes.Status401Unauthorized)]
	[ProducesResponseType(StatusCodes.Status404NotFound)]
	public async Task<ActionResult<UserDto>> FindAsync(Guid externalId, CancellationToken cancellationToken)
	{
		User? user = await userRepository.FindByExternalIdAsync(new UserExternalId(externalId), cancellationToken);
		return user is null ? NotFound() : Ok(UserMapper.ToDto(user));
	}
}
