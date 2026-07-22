using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using ZyunSoft.Identity.ApiClient.Contracts.Dtos.AuthFlow;
using ZyunSoft.Identity.Service.Http.Authentication.Project;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.IpAddress;
using ZyunSoft.Identity.Service.Workflows.AuthFlow.Authentication;

namespace ZyunSoft.Identity.Service.Http.Controllers.Api.AuthFlow;

/// <summary>Створює auth flow для цільових проєктів.</summary>
[ApiController]
[Authorize(AuthenticationSchemes = ProjectAuthenticationDefaults.Scheme)]
[Route("api/auth-flows")]
public sealed class AuthFlowController(
	StartAuthenticationWorkflow startAuthenticationWorkflow) : ControllerBase
{
	/// <summary>Створює flow і повертає одноразовий browser bootstrap-secret.</summary>
	[HttpPost]
	[ProducesResponseType<AuthFlowStartDto>(StatusCodes.Status200OK)]
	[ProducesResponseType(StatusCodes.Status401Unauthorized)]
	[ProducesResponseType(StatusCodes.Status400BadRequest)]
	public async Task<ActionResult<AuthFlowStartDto>> StartAsync(StartAuthFlowRequestDto request, CancellationToken cancellationToken)
	{
		if (!System.Net.IPAddress.TryParse(request.ClientIpAddress, out System.Net.IPAddress? address))
		{
			return BadRequest();
		}

		Features.AuthFlow.AuthFlow flow = await startAuthenticationWorkflow.ExecuteAsync(
			User.GetAuthenticatedProjectExternalId(),
			new IpAddress(address),
			cancellationToken: cancellationToken);
		var authorizationUrl = Url.Page(
			"/Auth/Flow/Index",
			pageHandler: null,
			values: new { flowId = flow.Id.Value, flowSecret = flow.Secret.Value },
			protocol: Request.Scheme,
			host: Request.Host.Value,
			fragment: null);
		return Ok(new AuthFlowStartDto(
			flow.Id.Value,
			flow.Secret.Value,
			authorizationUrl ?? throw new InvalidOperationException("Auth flow URL cannot be generated.")));
	}
}
