using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

using ZyunSoft.Identity.ApiClient.Contracts.Dtos.AuthFlow;
using ZyunSoft.Identity.Service.Features.AuthFlow;
using ZyunSoft.Identity.Service.Features.AuthFlow.Exceptions;
using ZyunSoft.Identity.Service.Features.AuthFlow.Steps.UserApproval;
using ZyunSoft.Identity.Service.Features.Project;
using ZyunSoft.Identity.Service.Features.User.Exceptions;
using ZyunSoft.Identity.Service.Features.User.TwoFactorAuthentication.Exceptions;
using ZyunSoft.Identity.Service.Http.AuthFlow;
using ZyunSoft.Identity.Service.Http.Telegram;
using ZyunSoft.Identity.Service.Razor.Configuration.Authentication;
using ZyunSoft.Identity.Service.SharedKernel.Enums;
using ZyunSoft.Identity.Service.Workflows.AuthFlow.Telegram;

using AuthFlowAggregate = ZyunSoft.Identity.Service.Features.AuthFlow.AuthFlow;

namespace ZyunSoft.Identity.Service.Http.Controllers.Api.Telegram;

/// <summary>API Mini App для QR-підтвердження auth flow.</summary>
[ApiController]
[Route("api/telegram/webapp/auth-flows")]
public sealed class WebAppAuthFlowController(
	TelegramWebAppAuthenticator telegramWebAppAuthenticator,
	AuthFlowRepository authFlowRepository,
	TelegramQrAuthenticationWorkflow telegramQrAuthenticationWorkflow,
	TelegramUserAuthorizationRequestWorkflow telegramUserAuthorizationRequestWorkflow,
	AuthFlowWebSocketNotifier authFlowWebSocketNotifier,
	IOptions<AuthenticationEnvironmentOptions> authenticationOptions) : ControllerBase
{
	/// <summary>Повертає дані сканованого auth flow перед підтвердженням.</summary>
	[HttpPost("preview")]
	[ProducesResponseType<TelegramAuthFlowPreviewDto>(StatusCodes.Status200OK)]
	[ProducesResponseType(StatusCodes.Status401Unauthorized)]
	[ProducesResponseType(StatusCodes.Status404NotFound)]
	[ProducesResponseType(StatusCodes.Status409Conflict)]
	public async Task<ActionResult<TelegramAuthFlowPreviewDto>> PreviewAsync(
		TelegramAuthFlowPreviewRequestDto request,
		CancellationToken cancellationToken)
	{
		try
		{
			var telegramUserId = telegramWebAppAuthenticator.Authenticate(request.InitData);
			if (!AuthFlowQrCode.TryParse(request.QrCode, out AuthFlowStartDto? credentials) || credentials is null)
			{
				return BadRequest();
			}

			AuthFlowAggregate flow = await GetFlowByQrCodeAsync(credentials, cancellationToken);
			if (flow.Step is UserApprovalStep)
			{
				TelegramUserAuthorizationRequestPreview preview = await telegramUserAuthorizationRequestWorkflow.PreviewAsync(
					flow.Id,
					telegramUserId,
					cancellationToken);
				return Ok(new TelegramAuthFlowPreviewDto(
					preview.ProjectName,
					preview.ProjectDescription,
					preview.Nickname,
					preview.RequiresTotp,
					[],
					null,
					IsUserAuthorizationRequest: true));
			}

			TelegramQrAuthenticationPreview authenticationPreview = await telegramQrAuthenticationWorkflow.PreviewAsync(
				flow.Id,
				new AuthFlowSecret(credentials.Secret),
				telegramUserId,
				cancellationToken);
			return Ok(ToDto(authenticationPreview, credentials));
		}
		catch (TelegramWebAppUnauthorizedException)
		{
			return Unauthorized();
		}
		catch (AuthFlowNotFoundException)
		{
			return NotFound();
		}
		catch (AuthFlowExpiredException)
		{
			return NotFound();
		}
		catch (UserProviderNotLinkedException)
		{
			return UnprocessableEntity(new { code = "telegram_not_linked" });
		}
		catch (AuthFlowInvalidTransitionException)
		{
			return Conflict();
		}
	}

	/// <summary>Відхиляє сканований адресний запит через Telegram.</summary>
	[HttpPost("reject")]
	[ProducesResponseType(StatusCodes.Status204NoContent)]
	[ProducesResponseType(StatusCodes.Status401Unauthorized)]
	[ProducesResponseType(StatusCodes.Status404NotFound)]
	[ProducesResponseType(StatusCodes.Status409Conflict)]
	public async Task<IActionResult> RejectAsync(
		TelegramAuthFlowRejectionRequestDto request,
		CancellationToken cancellationToken)
	{
		try
		{
			var telegramUserId = telegramWebAppAuthenticator.Authenticate(request.InitData);
			if (!AuthFlowQrCode.TryParse(request.QrCode, out AuthFlowStartDto? credentials) || credentials is null)
			{
				return BadRequest();
			}

			AuthFlowAggregate flow = await GetFlowByQrCodeAsync(credentials, cancellationToken);
			if (flow.Step is not UserApprovalStep)
			{
				return Conflict();
			}

			await telegramUserAuthorizationRequestWorkflow.RejectAsync(flow.Id, telegramUserId, cancellationToken);
			await authFlowWebSocketNotifier.NotifyUpdatedAsync(credentials.FlowId, CancellationToken.None);
			return NoContent();
		}
		catch (TelegramWebAppUnauthorizedException)
		{
			return Unauthorized();
		}
		catch (Exception exception) when (exception is AuthFlowNotFoundException or AuthFlowExpiredException)
		{
			return NotFound();
		}
		catch (UserProviderNotLinkedException)
		{
			return UnprocessableEntity(new { code = "telegram_not_linked" });
		}
		catch (AuthFlowInvalidTransitionException)
		{
			return Conflict();
		}
	}

	/// <summary>Підтверджує сканований auth flow через Telegram.</summary>
	[HttpPost("confirm")]
	[ProducesResponseType<TelegramAuthFlowConfirmationDto>(StatusCodes.Status200OK)]
	[ProducesResponseType(StatusCodes.Status401Unauthorized)]
	[ProducesResponseType(StatusCodes.Status404NotFound)]
	[ProducesResponseType(StatusCodes.Status409Conflict)]
	public async Task<ActionResult<TelegramAuthFlowConfirmationDto>> ConfirmAsync(
		TelegramAuthFlowConfirmationRequestDto request,
		CancellationToken cancellationToken)
	{
		try
		{
			var telegramUserId = telegramWebAppAuthenticator.Authenticate(request.InitData);
			if (!AuthFlowQrCode.TryParse(request.QrCode, out AuthFlowStartDto? credentials) || credentials is null)
			{
				return BadRequest();
			}

			AuthFlowAggregate flow = await GetFlowByQrCodeAsync(credentials, cancellationToken);
			if (flow.Step is UserApprovalStep)
			{
				TelegramUserAuthorizationRequestResult authorizationRequestResult = await telegramUserAuthorizationRequestWorkflow.ConfirmAsync(
					flow.Id,
					telegramUserId,
					request.TotpCode,
					cancellationToken);
				await authFlowWebSocketNotifier.NotifyUpdatedAsync(credentials.FlowId, CancellationToken.None);
				return Ok(new TelegramAuthFlowConfirmationDto(
					authorizationRequestResult.IsConfirmed,
					false,
					[.. authorizationRequestResult.MissingProviders.Select(ToProviderName)],
					authorizationRequestResult.IsConfirmed ? null : CreateFlowUrl(credentials)));
			}

			TelegramQrAuthenticationResult result = await telegramQrAuthenticationWorkflow.ConfirmAsync(
				flow.Id,
				new AuthFlowSecret(credentials.Secret),
				telegramUserId,
				request.TotpCode,
				new ProjectExternalId(authenticationOptions.Value.ProjectExternalId),
				cancellationToken);
			await authFlowWebSocketNotifier.NotifyUpdatedAsync(credentials.FlowId, CancellationToken.None);
			return Ok(new TelegramAuthFlowConfirmationDto(
				result.IsConfirmed,
				result.RequiresBrowserCompletion,
				[.. result.MissingProviders.Select(ToProviderName)],
				result.IsConfirmed ? null : CreateFlowUrl(credentials)));
		}
		catch (TelegramWebAppUnauthorizedException)
		{
			return Unauthorized();
		}
		catch (AuthFlowNotFoundException)
		{
			return NotFound();
		}
		catch (AuthFlowExpiredException)
		{
			return NotFound();
		}
		catch (UserProviderNotLinkedException)
		{
			return UnprocessableEntity(new { code = "telegram_not_linked" });
		}
		catch (TotpCodeInvalidException)
		{
			return UnprocessableEntity(new { code = "totp_invalid" });
		}
		catch (AuthFlowInvalidTransitionException)
		{
			return Conflict();
		}
	}

	private TelegramAuthFlowPreviewDto ToDto(TelegramQrAuthenticationPreview preview, AuthFlowStartDto credentials)
	{
		return new TelegramAuthFlowPreviewDto(
			preview.ProjectName,
			preview.ProjectDescription,
			preview.Nickname,
			preview.RequiresTotp,
			[.. preview.MissingProviders.Select(ToProviderName)],
			preview.MissingProviders.Count == 0 ? null : CreateFlowUrl(credentials),
			IsUserAuthorizationRequest: false);
	}

	private async Task<AuthFlowAggregate> GetFlowByQrCodeAsync(AuthFlowStartDto credentials, CancellationToken cancellationToken)
	{
		AuthFlowAggregate flow = await authFlowRepository.GetByIdAsync(new AuthFlowId(credentials.FlowId), cancellationToken);
		if (!flow.Secret.Matches(credentials.Secret))
		{
			throw new AuthFlowNotFoundException();
		}

		return flow;
	}

	private string? CreateFlowUrl(AuthFlowStartDto credentials)
	{
		return Url.Page(
			"/Auth/Flow/Index",
			values: new { flowId = credentials.FlowId, flowSecret = credentials.Secret });
	}

	private static string ToProviderName(Provider provider)
	{
		return provider.ToString();
	}
}

/// <summary>Запит попередньої перевірки QR-коду з Telegram Mini App.</summary>
public sealed record TelegramAuthFlowPreviewRequestDto(string? InitData, string? QrCode);

/// <summary>Запит підтвердження QR-авторизації з Telegram Mini App.</summary>
public sealed record TelegramAuthFlowConfirmationRequestDto(string? InitData, string? QrCode, string? TotpCode);

/// <summary>Запит відхилення сканованого адресного auth flow з Telegram Mini App.</summary>
public sealed record TelegramAuthFlowRejectionRequestDto(string? InitData, string? QrCode);

/// <summary>Дані сканованого auth flow для показу в Mini App.</summary>
public sealed record TelegramAuthFlowPreviewDto(
	string ProjectName,
	string? ProjectDescription,
	string Nickname,
	bool RequiresTotp,
	IReadOnlyCollection<string> MissingProviders,
	string? ContinueUrl,
	bool IsUserAuthorizationRequest);

/// <summary>Результат підтвердження auth flow у Mini App.</summary>
public sealed record TelegramAuthFlowConfirmationDto(
	bool IsConfirmed,
	bool RequiresBrowserCompletion,
	IReadOnlyCollection<string> MissingProviders,
	string? ContinueUrl);
