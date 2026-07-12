using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using ZyunSoft.Identity.Service.Features.AuthFlow;
using ZyunSoft.Identity.Service.Features.AuthFlow.Provider.Discord;
using ZyunSoft.Identity.Service.Features.User;
using ZyunSoft.Identity.Service.Features.User.NicknameReservation;

using ProviderEnum = ZyunSoft.Identity.Service.SharedKernel.Enums.Provider;

namespace ZyunSoft.Identity.Service.Razor.Pages.Api.Webhook.Discord;

/// <summary>
/// Discord OAuth callback.
/// </summary>
[AllowAnonymous]
[IgnoreAntiforgeryToken]
public sealed class IndexModel(
	AuthFlowRepository authFlowRepository,
	UserRepository userRepository,
	NicknameReservation userNicknameReservationService,
	IDiscordAuthService discordAuthService)
	: WebhookCallbackPageModelBase(authFlowRepository, userRepository, userNicknameReservationService)
{
	/// <inheritdoc />
	protected override ProviderEnum Provider => ProviderEnum.Discord;

	/// <inheritdoc />
	protected override string ProviderDisplayName => "Discord";

	/// <summary>
	/// Обробляє GET-запит із Discord OAuth callback.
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
		return discordAuthService.GetProviderUserIdAsync(authFlow, code, cancellationToken);
	}
}
