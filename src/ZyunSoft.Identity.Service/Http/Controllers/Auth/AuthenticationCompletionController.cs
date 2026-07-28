using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

using ZyunSoft.Identity.Service.Features.AuthFlow;
using ZyunSoft.Identity.Service.Features.AuthFlow.Exceptions;
using ZyunSoft.Identity.Service.Features.Project;
using ZyunSoft.Identity.Service.Razor.Configuration.Authentication;
using ZyunSoft.Identity.Service.Razor.Middlewares.Authentication;
using ZyunSoft.Identity.Service.Razor.Services.AuthFlow;
using ZyunSoft.Identity.Service.Workflows.AuthFlow.Authentication;

using AuthFlowAggregate = ZyunSoft.Identity.Service.Features.AuthFlow.AuthFlow;

namespace ZyunSoft.Identity.Service.Http.Controllers.Auth;

/// <summary>
/// Завершує браузерний callback сервісного проєкта після успішної авторизації.
/// </summary>
[Route("auth/complete")]
public sealed class AuthenticationCompletionController(
	AuthFlowRepository authFlowRepository,
	ProjectRepository projectRepository,
	ConfirmAuthenticationWorkflow confirmAuthenticationWorkflow,
	AuthFlowBrowserContext authFlowBrowserContext,
	IOptions<AuthenticationEnvironmentOptions> authenticationOptions) : Controller
{
	/// <summary>Створює браузерну сесію сервісного проєкта та повертає користувача на головну.</summary>
	[HttpGet]
	public async Task<IActionResult> Get(Guid flowId, string state, bool canceled, CancellationToken cancellationToken)
	{
		if (flowId == Guid.Empty || string.IsNullOrWhiteSpace(state))
		{
			return NotFound();
		}

		if (canceled)
		{
			authFlowBrowserContext.Clear();
			return LocalRedirect("/auth");
		}

		try
		{
			AuthFlowAggregate flow = await authFlowRepository.GetByIdAsync(new AuthFlowId(flowId), cancellationToken);
			if (!authFlowBrowserContext.HasAccess(flow) || !string.Equals(flow.State, state, StringComparison.Ordinal))
			{
				return NotFound();
			}

			Project identityProject = await projectRepository.GetByExternalIdAsync(
				new ProjectExternalId(authenticationOptions.Value.ProjectExternalId),
				cancellationToken);
			if (flow.ProjectId != identityProject.Id)
			{
				return NotFound();
			}

			ConfirmAuthenticationResult result = await confirmAuthenticationWorkflow.ExecuteAsync(
				flow.Id,
				identityProject.Id,
				cancellationToken);
			SessionAuthenticationCookie.Set(Response, result.SessionId.Value, result.Secret);
			await authFlowRepository.DeleteAsync(flow.Id, cancellationToken);
			authFlowBrowserContext.Clear();
			return LocalRedirect("/");
		}
		catch (AuthFlowNotFoundException)
		{
			return NotFound();
		}
		catch (AuthFlowExpiredException)
		{
			return StatusCode(StatusCodes.Status410Gone);
		}
		catch (AuthFlowInvalidTransitionException)
		{
			return Conflict();
		}
	}
}
