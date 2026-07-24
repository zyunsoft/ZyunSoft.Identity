using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

using ZyunSoft.Identity.ApiClient.Contracts.Constants;
using ZyunSoft.Identity.ApiClient.Contracts.Dtos;
using ZyunSoft.Identity.ApiClient.Contracts.Dtos.AuthFlow;
using ZyunSoft.Identity.Service.Features.Project;
using ZyunSoft.Identity.Service.Features.Project.Exceptions;
using ZyunSoft.Identity.Service.Features.User;
using ZyunSoft.Identity.Service.Features.User.Exceptions;
using ZyunSoft.Identity.Service.Http.Authentication.Project;
using ZyunSoft.Identity.Service.Http.UserAuthorizationRequests;
using ZyunSoft.Identity.Service.Razor.Configuration.Authentication;
using ZyunSoft.Identity.Service.SharedKernel.Exceptions;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.IpAddress;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.Nickname;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.Nickname.Exceptions;
using ZyunSoft.Identity.Service.Workflows.AuthFlow.Authentication;

namespace ZyunSoft.Identity.Service.Http.Controllers.Api.AuthFlow;

/// <summary>Створює auth flow для цільових проєктів.</summary>
[ApiController]
[Authorize(AuthenticationSchemes = ProjectAuthenticationDefaults.Scheme)]
[Route("api/auth-flows")]
public sealed class AuthFlowController(
	StartAuthenticationWorkflow startAuthenticationWorkflow,
	StartUserAuthorizationRequestWorkflow startUserAuthorizationRequestWorkflow,
	UserAuthorizationRequestWebSocketNotifier userAuthorizationRequestWebSocketNotifier,
	IOptions<AuthenticationEnvironmentOptions> authenticationOptions) : ControllerBase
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
			return BadRequest(new IdentityApiErrorDto(IdentityApiErrorCodes.ClientIpAddressInvalid));
		}
		if (User.GetAuthenticatedProjectExternalId() == new ProjectExternalId(authenticationOptions.Value.ProjectExternalId))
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

	/// <summary>Створює адресний запит авторизації, який побачить лише користувач із вказаним нікнеймом.</summary>
	[HttpPost("user-requests")]
	[ProducesResponseType<AuthFlowStartDto>(StatusCodes.Status200OK)]
	[ProducesResponseType<IdentityApiErrorDto>(StatusCodes.Status400BadRequest)]
	[ProducesResponseType<IdentityApiErrorDto>(StatusCodes.Status404NotFound)]
	public async Task<ActionResult<AuthFlowStartDto>> StartUserRequestAsync(
		StartUserAuthorizationRequestDto request,
		CancellationToken cancellationToken)
	{
		if (!System.Net.IPAddress.TryParse(request.ClientIpAddress, out System.Net.IPAddress? address))
		{
			return BadRequest(new IdentityApiErrorDto(IdentityApiErrorCodes.ClientIpAddressInvalid));
		}

		try
		{
			UserAuthorizationRequestStartResult result = await startUserAuthorizationRequestWorkflow.ExecuteAsync(
				User.GetAuthenticatedProjectExternalId(),
				new Nickname(request.Nickname ?? string.Empty),
				new IpAddress(address),
				cancellationToken);
			if (result.IsCreated && result.Flow.TargetUserId is { } userId)
			{
				await userAuthorizationRequestWebSocketNotifier.NotifyCreatedAsync(userId, cancellationToken);
			}
			return Ok(new AuthFlowStartDto(result.Flow.Id.Value, result.Flow.Secret.Value));
		}
		catch (UserNotFoundException)
		{
			return NotFound(new IdentityApiErrorDto(IdentityApiErrorCodes.UserAuthorizationRequestTargetUnavailable));
		}
		catch (ProjectNotFoundException)
		{
			return NotFound(new IdentityApiErrorDto(IdentityApiErrorCodes.UserAuthorizationRequestProjectUnavailable));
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
		catch (DomainException)
		{
			return BadRequest(new IdentityApiErrorDto(IdentityApiErrorCodes.UserAuthorizationRequestInvalid));
		}
	}

	/// <summary>Створює адресний запит авторизації для користувача з указаним UUID.</summary>
	[HttpPost("user-requests/by-user-id")]
	[ProducesResponseType<AuthFlowStartDto>(StatusCodes.Status200OK)]
	[ProducesResponseType<IdentityApiErrorDto>(StatusCodes.Status400BadRequest)]
	[ProducesResponseType<IdentityApiErrorDto>(StatusCodes.Status404NotFound)]
	public async Task<ActionResult<AuthFlowStartDto>> StartUserRequestByExternalIdAsync(
		StartUserAuthorizationRequestByExternalIdDto request,
		CancellationToken cancellationToken)
	{
		if (request.UserExternalId == Guid.Empty)
		{
			return BadRequest(new IdentityApiErrorDto(IdentityApiErrorCodes.UserAuthorizationRequestInvalid));
		}
		if (!System.Net.IPAddress.TryParse(request.ClientIpAddress, out System.Net.IPAddress? address))
		{
			return BadRequest(new IdentityApiErrorDto(IdentityApiErrorCodes.ClientIpAddressInvalid));
		}

		try
		{
			UserAuthorizationRequestStartResult result = await startUserAuthorizationRequestWorkflow.ExecuteAsync(
				User.GetAuthenticatedProjectExternalId(),
				new UserExternalId(request.UserExternalId),
				new IpAddress(address),
				cancellationToken);
			if (result.IsCreated && result.Flow.TargetUserId is { } userId)
			{
				await userAuthorizationRequestWebSocketNotifier.NotifyCreatedAsync(userId, cancellationToken);
			}

			return Ok(new AuthFlowStartDto(result.Flow.Id.Value, result.Flow.Secret.Value));
		}
		catch (UserNotFoundException)
		{
			return NotFound(new IdentityApiErrorDto(IdentityApiErrorCodes.UserAuthorizationRequestTargetUnavailable));
		}
		catch (ProjectNotFoundException)
		{
			return NotFound(new IdentityApiErrorDto(IdentityApiErrorCodes.UserAuthorizationRequestProjectUnavailable));
		}
		catch (DomainException)
		{
			return BadRequest(new IdentityApiErrorDto(IdentityApiErrorCodes.UserAuthorizationRequestInvalid));
		}
	}
}
