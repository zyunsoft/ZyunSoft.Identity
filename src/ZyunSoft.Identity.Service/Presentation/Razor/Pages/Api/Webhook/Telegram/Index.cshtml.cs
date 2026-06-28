using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using ZyunSoft.Identity.Service.Application.Features.Auth.Services;
using ZyunSoft.Identity.Service.Application.Features.User.Services;
using ZyunSoft.Identity.Service.Domain.AuthFlow;
using ZyunSoft.Identity.Service.Domain.User;

using ProviderEnum = ZyunSoft.Identity.Service.Domain.Shared.Enums.Provider;

namespace ZyunSoft.Identity.Service.Presentation.Razor.Pages.Api.Webhook.Telegram;

/// <summary>
/// Telegram OAuth callback.
/// </summary>
[AllowAnonymous]
[IgnoreAntiforgeryToken]
public sealed class IndexModel(
	AuthFlowRepository authFlowRepository,
	UserRepository userRepository,
	UserNicknameReservationService userNicknameReservationService,
	ITelegramAuthService telegramAuthService)
	: WebhookCallbackPageModelBase(authFlowRepository, userRepository, userNicknameReservationService)
{
	/// <inheritdoc />
	protected override ProviderEnum Provider => ProviderEnum.Telegram;

	/// <inheritdoc />
	protected override string ProviderDisplayName => "Telegram";

	/// <summary>
	/// Обробляє GET-запит із Telegram OAuth callback.
	/// </summary>
	public Task<IActionResult> OnGetAsync(
		string? code = null,
		string? state = null,
		string? error = null,
		string? errorDescription = null,
		CancellationToken cancellationToken = default)
	{
		return HandleCallbackAsync(code, state, error, errorDescription, cancellationToken);
	}

	/// <inheritdoc />
	protected override Task<string> GetProviderUserIdAsync(
		AuthFlow authFlow,
		string code,
		CancellationToken cancellationToken)
	{
		return telegramAuthService.GetProviderUserIdAsync(authFlow, code, cancellationToken);
	}
}
