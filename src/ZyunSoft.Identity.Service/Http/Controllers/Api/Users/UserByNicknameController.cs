using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using ZyunSoft.Identity.ApiClient.Contracts.Constants;
using ZyunSoft.Identity.ApiClient.Contracts.Dtos;
using ZyunSoft.Identity.ApiClient.Contracts.Dtos.User;
using ZyunSoft.Identity.Service.Features.User;
using ZyunSoft.Identity.Service.Http.Authentication.Project;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.Nickname;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.Nickname.Exceptions;

namespace ZyunSoft.Identity.Service.Http.Controllers.Api.Users;

/// <summary>Надає цільовому проєкту користувача за нікнеймом.</summary>
[ApiController]
[Authorize(AuthenticationSchemes = ProjectAuthenticationDefaults.Scheme)]
[Route("api/users")]
public sealed class UserByNicknameController(UserRepository userRepository) : ControllerBase
{
	/// <summary>Повертає користувача за його нікнеймом.</summary>
	[HttpGet("by-nickname/{nickname}")]
	[ProducesResponseType<UserDto>(StatusCodes.Status200OK)]
	[ProducesResponseType(StatusCodes.Status401Unauthorized)]
	[ProducesResponseType(StatusCodes.Status404NotFound)]
	[ProducesResponseType(StatusCodes.Status400BadRequest)]
	public async Task<ActionResult<UserDto>> FindAsync(
		string nickname,
		CancellationToken cancellationToken)
	{
		try
		{
			User? user = await userRepository.FindByNicknameAsync(
				new Nickname(nickname),
				cancellationToken);

			return user is null
				? NotFound()
				: Ok(UserMapper.ToDto(user));
		}
		catch (NicknameEmptyException)
		{
			return BadRequest(new IdentityApiErrorDto(IdentityApiErrorCodes.NicknameEmpty));
		}
		catch (NicknameTooShortException)
		{
			return BadRequest(new IdentityApiErrorDto(IdentityApiErrorCodes.NicknameTooShort));
		}
		catch (NicknameTooLongException)
		{
			return BadRequest(new IdentityApiErrorDto(IdentityApiErrorCodes.NicknameTooLong));
		}
		catch (NicknameInvalidCharactersException)
		{
			return BadRequest(new IdentityApiErrorDto(IdentityApiErrorCodes.NicknameInvalidCharacters));
		}
	}
}
