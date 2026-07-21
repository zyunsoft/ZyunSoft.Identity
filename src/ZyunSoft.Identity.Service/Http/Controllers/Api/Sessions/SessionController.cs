using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using ZyunSoft.Identity.ApiClient.Contracts.Constants;
using ZyunSoft.Identity.Service.Features.Session;
using ZyunSoft.Identity.Service.Features.Session.Logout;
using ZyunSoft.Identity.Service.Http.Authentication.Project;
using ZyunSoft.Identity.Service.Http.Authentication.Session;

namespace ZyunSoft.Identity.Service.Http.Controllers.Api.Sessions;

/// <summary>
/// Керує автентифікованою сесією проєкта.
/// </summary>
[ApiController]
[Authorize(AuthenticationSchemes = ProjectAuthenticationDefaults.Scheme)]
[Route("api/sessions/{sessionId:guid}")]
public sealed class SessionController(
	SessionAuthenticator sessionAuthenticator,
	LogoutSession logoutSession) : ControllerBase
{
	/// <summary>
	/// Завершує сесію, автентифіковану секретом сесії та credentials проєкта.
	/// </summary>
	/// <param name="sessionId">Ідентифікатор сесії.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Порожню успішну відповідь.</returns>
	[HttpDelete]
	[ProducesResponseType(StatusCodes.Status204NoContent)]
	[ProducesResponseType(StatusCodes.Status401Unauthorized)]
	[ProducesResponseType(StatusCodes.Status404NotFound)]
	public async Task<IActionResult> DeleteAsync(Guid sessionId, CancellationToken cancellationToken)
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

		await logoutSession.ExecuteAsync(session.Id, cancellationToken);
		return NoContent();
	}
}
