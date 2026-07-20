using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using ZyunSoft.Identity.ApiClient.Contracts.Constants;
using ZyunSoft.Identity.ApiClient.Contracts.Dtos.Session;
using ZyunSoft.Identity.Service.Features.Session;
using ZyunSoft.Identity.Service.Features.User.TwoFactorAuthentication;
using ZyunSoft.Identity.Service.Features.User.TwoFactorAuthentication.Exceptions;
using ZyunSoft.Identity.Service.Http.Authentication.Project;
using ZyunSoft.Identity.Service.Http.Authentication.Session;

namespace ZyunSoft.Identity.Service.Http.Controllers.Api.Sessions;

/// <summary>
/// Надає цільовому проєкту доступ до двоетапної перевірки користувача сесії.
/// </summary>
[ApiController]
[Authorize(AuthenticationSchemes = ProjectAuthenticationDefaults.Scheme)]
[Route("api/sessions/{sessionId:guid}/two-factor-authentication")]
public sealed class TwoFactorAuthenticationController(
	SessionAuthenticator sessionAuthenticator,
	UserTotpAuthentication userTotpAuthentication) : ControllerBase
{
	/// <summary>
	/// Повертає стан двоетапної перевірки користувача сесії.
	/// </summary>
	/// <param name="sessionId">Ідентифікатор активної сесії.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Стан двоетапної перевірки.</returns>
	[HttpGet]
	[ProducesResponseType<SessionTwoFactorAuthenticationStatusDto>(StatusCodes.Status200OK)]
	[ProducesResponseType(StatusCodes.Status401Unauthorized)]
	[ProducesResponseType(StatusCodes.Status404NotFound)]
	public async Task<ActionResult<SessionTwoFactorAuthenticationStatusDto>> GetStatusAsync(
		Guid sessionId,
		CancellationToken cancellationToken)
	{
		Session? session = await GetAuthenticatedSessionAsync(sessionId, cancellationToken);
		if (session is null)
		{
			return NotFound();
		}

		var isEnabled = await userTotpAuthentication.IsEnabledAsync(session.Data.UserId, cancellationToken);
		return Ok(new SessionTwoFactorAuthenticationStatusDto(isEnabled));
	}

	/// <summary>
	/// Перевіряє TOTP-код для користувача сесії.
	/// </summary>
	/// <param name="sessionId">Ідентифікатор активної сесії.</param>
	/// <param name="request">Код із застосунку-автентифікатора.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Порожню успішну відповідь, якщо код чинний.</returns>
	[HttpPost("verify")]
	[ProducesResponseType(StatusCodes.Status204NoContent)]
	[ProducesResponseType(StatusCodes.Status400BadRequest)]
	[ProducesResponseType(StatusCodes.Status401Unauthorized)]
	[ProducesResponseType(StatusCodes.Status404NotFound)]
	[ProducesResponseType(StatusCodes.Status409Conflict)]
	public async Task<IActionResult> VerifyAsync(
		Guid sessionId,
		VerifySessionTwoFactorAuthenticationRequestDto request,
		CancellationToken cancellationToken)
	{
		Session? session = await GetAuthenticatedSessionAsync(sessionId, cancellationToken);
		if (session is null)
		{
			return NotFound();
		}

		if (!await userTotpAuthentication.IsEnabledAsync(session.Data.UserId, cancellationToken))
		{
			return Conflict();
		}

		try
		{
			await userTotpAuthentication.VerifyForAuthenticationAsync(session.Data.UserId, request.Code, cancellationToken);
			return NoContent();
		}
		catch (TotpCodeInvalidException)
		{
			return BadRequest();
		}
	}

	private Task<Session?> GetAuthenticatedSessionAsync(Guid sessionId, CancellationToken cancellationToken)
	{
		return sessionAuthenticator.AuthenticateAsync(
			sessionId,
			User.GetAuthenticatedProjectId(),
			Request.Headers[SessionAuthenticationHeaderNames.SessionSecret].FirstOrDefault(),
			cancellationToken);
	}
}
