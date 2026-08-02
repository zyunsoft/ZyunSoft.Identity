using Microsoft.AspNetCore.Mvc;

using ZyunSoft.Identity.Service.Features.AuthFlow;
using ZyunSoft.Identity.Service.Features.AuthFlow.Exceptions;
using ZyunSoft.Identity.Service.Features.User.Exceptions;
using ZyunSoft.Identity.Service.Features.User.TwoFactorAuthentication.Exceptions;
using ZyunSoft.Identity.Service.Http.AuthFlow;
using ZyunSoft.Identity.Service.Http.Telegram;
using ZyunSoft.Identity.Service.Workflows.AuthFlow.Telegram;

namespace ZyunSoft.Identity.Service.Http.Controllers.Api.Telegram;

/// <summary>API Telegram Mini App для адресних запитів на авторизацію.</summary>
[ApiController]
[Route("api/telegram/webapp/authorization-requests")]
public sealed class WebAppUserAuthorizationRequestController(
	TelegramWebAppAuthenticator telegramWebAppAuthenticator,
	TelegramUserAuthorizationRequestWorkflow telegramUserAuthorizationRequestWorkflow,
	AuthFlowWebSocketNotifier authFlowWebSocketNotifier) : ControllerBase
{
	/// <summary>Повертає дані запиту перед підтвердженням.</summary>
	[HttpPost("preview")]
	public async Task<ActionResult<TelegramUserAuthorizationRequestPreviewDto>> PreviewAsync(
		TelegramUserAuthorizationRequestPreviewRequestDto request,
		CancellationToken cancellationToken)
	{
		try
		{
			var telegramUserId = telegramWebAppAuthenticator.Authenticate(request.InitData);
			TelegramUserAuthorizationRequestPreview preview = await telegramUserAuthorizationRequestWorkflow.PreviewAsync(
				new AuthFlowId(request.FlowId), telegramUserId, cancellationToken);
			return Ok(new TelegramUserAuthorizationRequestPreviewDto(
				preview.ProjectName,
				preview.ProjectDescription,
				preview.RequiresTotp,
				preview.RequiresBrowserCompletion
					? $"/auth/{request.FlowId:D}?flowSecret={preview.FlowSecret}"
					: null));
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

	/// <summary>Підтверджує адресний запит у Telegram Mini App.</summary>
	[HttpPost("confirm")]
	public async Task<ActionResult<TelegramUserAuthorizationRequestConfirmationDto>> ConfirmAsync(
		TelegramUserAuthorizationRequestConfirmationRequestDto request,
		CancellationToken cancellationToken)
	{
		try
		{
			var telegramUserId = telegramWebAppAuthenticator.Authenticate(request.InitData);
			TelegramUserAuthorizationRequestResult result = await telegramUserAuthorizationRequestWorkflow.ConfirmAsync(
				new AuthFlowId(request.FlowId), telegramUserId, request.TotpCode, cancellationToken);
			await authFlowWebSocketNotifier.NotifyUpdatedAsync(request.FlowId, CancellationToken.None);
			return Ok(new TelegramUserAuthorizationRequestConfirmationDto(
				result.IsConfirmed,
				[.. result.MissingProviders.Select(provider => provider.ToString())],
				result.IsConfirmed && !result.RequiresBrowserCompletion
					? null
					: $"/auth/{result.Flow.Id.Value:D}?flowSecret={result.Flow.Secret.Value}",
				result.RequiresBrowserCompletion));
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

	/// <summary>Відхиляє адресний запит у Telegram Mini App.</summary>
	[HttpPost("reject")]
	public async Task<IActionResult> RejectAsync(
		TelegramUserAuthorizationRequestPreviewRequestDto request,
		CancellationToken cancellationToken)
	{
		try
		{
			var telegramUserId = telegramWebAppAuthenticator.Authenticate(request.InitData);
			await telegramUserAuthorizationRequestWorkflow.RejectAsync(new AuthFlowId(request.FlowId), telegramUserId, cancellationToken);
			await authFlowWebSocketNotifier.NotifyUpdatedAsync(request.FlowId, CancellationToken.None);
			return NoContent();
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
}

/// <summary>Запит даних адресного auth flow з Telegram Mini App.</summary>
public sealed record TelegramUserAuthorizationRequestPreviewRequestDto(string? InitData, Guid FlowId);

/// <summary>Запит підтвердження адресного auth flow з Telegram Mini App.</summary>
public sealed record TelegramUserAuthorizationRequestConfirmationRequestDto(string? InitData, Guid FlowId, string? TotpCode);

/// <summary>Дані адресного auth flow для відображення в Mini App.</summary>
public sealed record TelegramUserAuthorizationRequestPreviewDto(
	string ProjectName,
	string? ProjectDescription,
	bool RequiresTotp,
	string? ContinueUrl);

/// <summary>Результат підтвердження адресного auth flow у Mini App.</summary>
public sealed record TelegramUserAuthorizationRequestConfirmationDto(
	bool IsConfirmed,
	IReadOnlyCollection<string> MissingProviders,
	string? ContinueUrl,
	bool RequiresBrowserCompletion);
