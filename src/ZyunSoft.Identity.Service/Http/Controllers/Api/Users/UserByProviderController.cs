using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using ZyunSoft.Identity.ApiClient.Contracts.Constants;
using ZyunSoft.Identity.ApiClient.Contracts.Dtos;
using ZyunSoft.Identity.ApiClient.Contracts.Dtos.User;
using ZyunSoft.Identity.Service.Features.Session;
using ZyunSoft.Identity.Service.Features.User;
using ZyunSoft.Identity.Service.Http.Authentication.Project;
using ZyunSoft.Identity.Service.SharedKernel.Enums;

namespace ZyunSoft.Identity.Service.Http.Controllers.Api.Users;

/// <summary>
/// Надає цільовому проєкту користувача за ідентифікатором зовнішнього провайдера.
/// </summary>
[ApiController]
[Authorize(AuthenticationSchemes = ProjectAuthenticationDefaults.Scheme)]
[Route("api/users/providers")]
public sealed class UserByProviderController(
	UserRepository userRepository,
	SessionRepository sessionRepository) : ControllerBase
{
	/// <summary>
	/// Повертає користувача, якщо він має активну сесію в поточному проєкті.
	/// </summary>
	/// <param name="provider">Числове значення провайдера.</param>
	/// <param name="providerId">Ідентифікатор користувача у провайдера.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Дані користувача.</returns>
	[HttpGet("{provider:long}/{providerId}")]
	[ProducesResponseType<UserDto>(StatusCodes.Status200OK)]
	[ProducesResponseType(StatusCodes.Status400BadRequest)]
	[ProducesResponseType(StatusCodes.Status401Unauthorized)]
	[ProducesResponseType(StatusCodes.Status404NotFound)]
	public async Task<ActionResult<UserDto>> FindAsync(
		long provider,
		string providerId,
		CancellationToken cancellationToken)
	{
		if (string.IsNullOrWhiteSpace(providerId)
			|| !Enum.IsDefined((Provider)provider)
			|| provider == (long)Provider.None)
		{
			return BadRequest(new IdentityApiErrorDto(IdentityApiErrorCodes.ProviderInvalid));
		}

		User? user = await userRepository.FindByProviderAsync((Provider)provider, providerId, cancellationToken);
		if (user is null || !await sessionRepository.HasActiveForUserAndProjectAsync(
			user.Id,
			User.GetAuthenticatedProjectId(),
			cancellationToken))
		{
			return NotFound();
		}

		return Ok(UserMapper.ToDto(user));
	}
}
