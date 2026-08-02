using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using ZyunSoft.Identity.ApiClient.Contracts.Dtos.Session;
using ZyunSoft.Identity.Service.Features.AuthFlow;
using ZyunSoft.Identity.Service.Features.AuthFlow.Exceptions;
using ZyunSoft.Identity.Service.Http.Authentication.Project;
using ZyunSoft.Identity.Service.Http.AuthFlow;
using ZyunSoft.Identity.Service.Workflows.AuthFlow.Authentication;

namespace ZyunSoft.Identity.Service.Http.Controllers.Api.AuthFlow;

/// <summary>
/// Створює сесію цільового проєкта з уже підтвердженого auth flow.
/// </summary>
[ApiController]
[Authorize(AuthenticationSchemes = ProjectAuthenticationDefaults.Scheme)]
[Route("api/auth-flows")]
public sealed class AuthFlowSessionController(
	ConfirmAuthenticationWorkflow confirmAuthenticationWorkflow,
	AuthFlowWebSocketNotifier authFlowWebSocketNotifier) : ControllerBase
{
	/// <summary>
	/// Створює сесію цільового проєкта для доставленого auth flow.
	/// </summary>
	/// <param name="flowId">Ідентифікатор доставленого auth flow.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Одноразові credentials створеної сесії.</returns>
	[HttpPost("{flowId:guid}/session")]
	[ProducesResponseType<SessionCredentialsDto>(StatusCodes.Status200OK)]
	[ProducesResponseType(StatusCodes.Status401Unauthorized)]
	[ProducesResponseType(StatusCodes.Status404NotFound)]
	[ProducesResponseType(StatusCodes.Status409Conflict)]
	public async Task<ActionResult<SessionCredentialsDto>> CreateSessionAsync(Guid flowId, CancellationToken cancellationToken)
	{
		try
		{
			ConfirmAuthenticationResult result = await confirmAuthenticationWorkflow.ExecuteAsync(
				new AuthFlowId(flowId),
				User.GetAuthenticatedProjectId(),
				cancellationToken);
			await authFlowWebSocketNotifier.NotifyUpdatedAsync(flowId, CancellationToken.None);
			return Ok(new SessionCredentialsDto(result.SessionId.Value, result.Secret));
		}
		catch (AuthFlowNotFoundException)
		{
			return NotFound();
		}
		catch (AuthFlowExpiredException)
		{
			return NotFound();
		}
		catch (AuthFlowInvalidTransitionException)
		{
			return Conflict();
		}
	}
}
