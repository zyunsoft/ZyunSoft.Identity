using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

using ZyunSoft.Identity.Service.Features.User;
using ZyunSoft.Identity.Service.Features.User.TwoFactorAuthentication;
using ZyunSoft.Identity.Service.Razor.Constants;
using ZyunSoft.Identity.Service.Razor.Mapping;
using ZyunSoft.Identity.Service.Razor.Middlewares.Authentication;
using ZyunSoft.Identity.Service.Razor.Pages.Settings.Resources;
using ZyunSoft.Identity.Service.SharedKernel.Exceptions;
using ZyunSoft.Identity.Service.Workflows.UserAccountManagement;

namespace ZyunSoft.Identity.Service.Razor.Pages.Settings.Totp;

/// <summary>
/// Налаштовує двоетапну перевірку поточного користувача.
/// </summary>
[Authorize(AuthenticationSchemes = AuthenticationDefaults.Scheme)]
public sealed class IndexModel(
	UserTotpAuthentication userTotpAuthentication,
	UserTwoFactorAuthenticationWorkflow userTwoFactorAuthenticationWorkflow,
	UserRepository userRepository,
	IStringLocalizer<SettingsResource> localizer) : PageModel
{
	/// <summary>Тимчасовий ключ TOTP до підтвердження.</summary>
	[BindProperty]
	public string? PendingTotpSecret { get; set; }

	/// <summary>Посилання для додавання TOTP у застосунок.</summary>
	public Uri? PendingTotpUri { get; private set; }

	/// <summary>Код із застосунку-автентифікатора.</summary>
	[BindProperty]
	public string? TotpCode { get; set; }

	/// <summary>Відкриває сторінку налаштування та створює тимчасовий ключ TOTP.</summary>
	public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
	{
		if (!await EnsureTotpIsDisabledAsync(cancellationToken))
		{
			return RedirectToPage("/Settings/Index");
		}

		try
		{
			TotpSetup setup = await userTotpAuthentication.BeginSetupAsync(User.GetRequiredUserId(), cancellationToken);
			PendingTotpSecret = setup.Secret;
			PendingTotpUri = setup.Uri;
		}
		catch (DomainException exception)
		{
			ModelState.AddModelError(string.Empty, TotpErrorMessageMapper.Map(exception, localizer));
		}

		return Page();
	}

	/// <summary>Створює новий ключ TOTP після явного підтвердження користувача.</summary>
	public async Task<IActionResult> OnPostStartAsync(CancellationToken cancellationToken)
	{
		if (!await EnsureTotpIsDisabledAsync(cancellationToken))
		{
			return RedirectToPage("/Settings/Index");
		}

		try
		{
			TotpSetup setup = await userTotpAuthentication.BeginSetupAsync(User.GetRequiredUserId(), cancellationToken);
			PendingTotpSecret = setup.Secret;
			PendingTotpUri = setup.Uri;
			return Page();
		}
		catch (DomainException exception)
		{
			ModelState.AddModelError(string.Empty, TotpErrorMessageMapper.Map(exception, localizer));
			return Page();
		}
	}

	/// <summary>Підтверджує ключ TOTP і вмикає двоетапну перевірку.</summary>
	public async Task<IActionResult> OnPostEnableAsync(CancellationToken cancellationToken)
	{
		if (!await EnsureTotpIsDisabledAsync(cancellationToken))
		{
			return RedirectToPage("/Settings/Index");
		}

		try
		{
			await userTwoFactorAuthenticationWorkflow.EnableAsync(
				User.GetRequiredUserId(),
				PendingTotpSecret ?? string.Empty,
				new TotpCode(TotpCode ?? string.Empty),
				cancellationToken);
			TempData["SuccessMessage"] = localizer["TotpEnabled"].Value;
			return RedirectToPage("/Settings/Index");
		}
		catch (DomainException exception)
		{
			ModelState.AddModelError(string.Empty, TotpErrorMessageMapper.Map(exception, localizer));
			await RestorePendingTotpUriAsync(cancellationToken);
			return Page();
		}
	}

	private async Task<bool> EnsureTotpIsDisabledAsync(CancellationToken cancellationToken)
	{
		User user = await userRepository.GetByIdAsync(User.GetRequiredUserId(), cancellationToken);
		return !user.Data.HasTotp;
	}

	private async Task RestorePendingTotpUriAsync(CancellationToken cancellationToken)
	{
		if (string.IsNullOrWhiteSpace(PendingTotpSecret))
		{
			return;
		}

		try
		{
			PendingTotpUri = await userTotpAuthentication.RestoreSetupUriAsync(
				User.GetRequiredUserId(),
				PendingTotpSecret,
				cancellationToken);
		}
		catch (ArgumentException)
		{
			PendingTotpUri = null;
		}
	}
}
