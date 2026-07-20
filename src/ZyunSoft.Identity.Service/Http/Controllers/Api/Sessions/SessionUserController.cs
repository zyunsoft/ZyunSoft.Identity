using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using ZyunSoft.Identity.ApiClient.Contracts.Constants;
using ZyunSoft.Identity.ApiClient.Contracts.Dtos.User;
using ZyunSoft.Identity.Service.Features.Session;
using ZyunSoft.Identity.Service.Features.User;
using ZyunSoft.Identity.Service.Http.Authentication.Project;
using ZyunSoft.Identity.Service.Http.Authentication.Session;

namespace ZyunSoft.Identity.Service.Http.Controllers.Api.Sessions;

/// <summary>
/// Повертає користувача, якому належить автентифікована сесія проєкта.
/// </summary>
[ApiController]
[Authorize(AuthenticationSchemes = ProjectAuthenticationDefaults.Scheme)]
[Route("api/sessions/{sessionId:guid}/user")]
public sealed class SessionUserController(
	SessionAuthenticator sessionAuthenticator,
	UserRepository userRepository) : ControllerBase
{
	/// <summary>
	/// Повертає дані користувача активної сесії.
	/// </summary>
	/// <param name="sessionId">Ідентифікатор сесії.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Дані користувача.</returns>
	[HttpGet]
	[ProducesResponseType<UserDto>(StatusCodes.Status200OK)]
	[ProducesResponseType(StatusCodes.Status401Unauthorized)]
	[ProducesResponseType(StatusCodes.Status404NotFound)]
	public async Task<ActionResult<UserDto>> GetAsync(Guid sessionId, CancellationToken cancellationToken)
	{
		Session? session = await sessionAuthenticator.AuthenticateAsync(
			sessionId,
			User.GetAuthenticatedProjectId(),
			Request.Headers[SessionAuthenticationHeaderNames.SessionSecret].FirstOrDefault(),
			cancellationToken);
		if (session is null)
		{
			return NotFound();
		}

		User user = await userRepository.GetByIdAsync(session.Data.UserId, cancellationToken);
		return Ok(UserMapper.ToDto(user));
	}
}
