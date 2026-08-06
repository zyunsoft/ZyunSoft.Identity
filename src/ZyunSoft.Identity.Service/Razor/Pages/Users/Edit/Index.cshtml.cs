using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

using ZyunSoft.Identity.Service.Features.User;
using ZyunSoft.Identity.Service.Features.User.Exceptions;
using ZyunSoft.Identity.Service.Features.User.ExternalAccount;
using ZyunSoft.Identity.Service.Features.User.TwoFactorAuthentication.Exceptions;
using ZyunSoft.Identity.Service.Razor.Constants;
using ZyunSoft.Identity.Service.Razor.Mapping;
using ZyunSoft.Identity.Service.Razor.Middlewares.Authentication;
using ZyunSoft.Identity.Service.Razor.Pages.Users.Resources;
using ZyunSoft.Identity.Service.SharedKernel.Enums;
using ZyunSoft.Identity.Service.SharedKernel.Exceptions;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.Nickname;
using ZyunSoft.Identity.Service.Workflows.UserAccountManagement;

namespace ZyunSoft.Identity.Service.Razor.Pages.Users.Edit;

/// <summary>Картка керування користувачем.</summary>
[Authorize(AuthenticationSchemes = AuthenticationDefaults.Scheme, Policy = AuthorizationPolicies.ManageUsers)]
public sealed class IndexModel(
	UserManagementWorkflow userManagementWorkflow,
	UserRepository userRepository,
	IStringLocalizer<UsersResource> localizer) : PageModel
{
	/// <summary>Користувач, яким керує оператор.</summary>
	public User? ManagedUser { get; private set; }
	/// <summary>Чи має оператор увімкнену двоетапну перевірку.</summary>
	public bool OperatorHasTotp { get; private set; }

	/// <summary>Одноразове повідомлення про успішну дію.</summary>
	[TempData]
	public string? SuccessMessage { get; set; }

	/// <summary>Перше повідомлення помилки поточної форми.</summary>
	public string? ErrorMessage => ModelState.Values
		.SelectMany(entry => entry.Errors)
		.Select(error => error.ErrorMessage)
		.FirstOrDefault(message => !string.IsNullOrWhiteSpace(message));

	/// <summary>Новий нікнейм.</summary>
	[BindProperty] public string? Nickname { get; set; }
	/// <summary>Код TOTP оператора.</summary>
	[BindProperty] public string? TotpCode { get; set; }
	/// <summary>Нікнейм для підтвердження видалення.</summary>
	[BindProperty] public string? ConfirmationNickname { get; set; }
	/// <summary>Ідентифікатор зовнішнього акаунта.</summary>
	[BindProperty] public string? ProviderId { get; set; }
	/// <summary>Провайдер дії, яку потрібно повторно показати у модальному вікні.</summary>
	public Provider? PendingProvider { get; private set; }

	/// <summary>Усі способи входу, якими можна керувати.</summary>
	public static IReadOnlyCollection<Provider> SupportedProviders { get; } = [
		Provider.Discord,
		Provider.Telegram,
		Provider.Google
	];

	/// <summary>Завантажує картку користувача.</summary>
	public async Task<IActionResult> OnGetAsync(long id, CancellationToken cancellationToken)
	{
		return await LoadAsync(id, cancellationToken) ? Page() : NotFound();
	}

	/// <summary>Змінює нікнейм.</summary>
	public async Task<IActionResult> OnPostChangeNicknameAsync(long id, CancellationToken cancellationToken)
	{
		try
		{
			await userManagementWorkflow.ChangeNicknameAsync(User.GetRequiredUserId(), new UserId(id), new Nickname(Nickname ?? string.Empty), TotpCode, cancellationToken);
			TempData[nameof(SuccessMessage)] = localizer["NicknameUpdated"].Value;
			return RedirectToPage(new { id });
		}
		catch (DomainException exception)
		{
			ModelState.AddModelError(
				exception is TotpCodeInvalidException ? nameof(TotpCode) : nameof(Nickname),
				UserEditErrorMessageMapper.Map(exception, localizer));
			_ = await LoadAsync(id, cancellationToken);
			return Page();
		}
	}

	/// <summary>Додає або змінює спосіб входу; порожній ідентифікатор відв'язує його.</summary>
	public async Task<IActionResult> OnPostSetProviderAsync(long id, Provider provider, CancellationToken cancellationToken)
	{
		var normalizedProviderId = ProviderId?.Trim() ?? string.Empty;

		if (string.IsNullOrEmpty(normalizedProviderId))
		{
			try
			{
				User managedUser = await userManagementWorkflow.GetAsync(User.GetRequiredUserId(), new UserId(id), cancellationToken);
				UserExternalAccount? account = managedUser.Data.FindExternalAccount(provider);
				if (account is null)
				{
					ModelState.AddModelError(
						nameof(ProviderId),
						UserEditErrorMessageMapper.Map(new UserProviderNotLinkedException(), localizer));
					PendingProvider = provider;
					_ = await LoadAsync(id, cancellationToken);
					return Page();
				}

				await userManagementWorkflow.UnlinkProviderAsync(
					User.GetRequiredUserId(),
					new UserId(id),
					provider,
					account.ProviderIdentity.ProviderId,
					TotpCode,
					cancellationToken);
				TempData[nameof(SuccessMessage)] = localizer["ProviderRemoved"].Value;
				return RedirectToPage(new { id });
			}
			catch (DomainException exception)
			{
				PendingProvider = provider;
				ModelState.AddModelError(
					exception is TotpCodeInvalidException ? nameof(TotpCode) : nameof(ProviderId),
					UserEditErrorMessageMapper.Map(exception, localizer));
				_ = await LoadAsync(id, cancellationToken);
				return Page();
			}
		}

		try
		{
			await userManagementWorkflow.SetProviderAsync(
				User.GetRequiredUserId(),
				new UserId(id),
				provider,
				normalizedProviderId,
				TotpCode,
				cancellationToken);
			TempData[nameof(SuccessMessage)] = localizer["ProviderUpdated"].Value;
			return RedirectToPage(new { id });
		}
		catch (DomainException exception)
		{
			PendingProvider = provider;
			ModelState.AddModelError(
				exception is TotpCodeInvalidException ? nameof(TotpCode) : nameof(ProviderId),
				UserEditErrorMessageMapper.Map(exception, localizer));
			_ = await LoadAsync(id, cancellationToken);
			return Page();
		}
	}

	/// <summary>Видаляє користувача.</summary>
	public async Task<IActionResult> OnPostDeleteAsync(long id, CancellationToken cancellationToken)
	{
		try
		{
			await userManagementWorkflow.DeleteAsync(User.GetRequiredUserId(), new UserId(id), ConfirmationNickname, TotpCode, cancellationToken);
			TempData[nameof(SuccessMessage)] = localizer["UserDeleted"].Value;
			return RedirectToPage("/Users/Index");
		}
		catch (DomainException exception)
		{
			ModelState.AddModelError(
				exception is TotpCodeInvalidException ? nameof(TotpCode) : nameof(ConfirmationNickname),
				UserEditErrorMessageMapper.Map(exception, localizer));
			_ = await LoadAsync(id, cancellationToken);
			return Page();
		}
	}

	private async Task<bool> LoadAsync(long id, CancellationToken cancellationToken)
	{
		try
		{
			ViewData["Title"] = localizer["Title"].Value;
			ManagedUser = await userManagementWorkflow.GetAsync(User.GetRequiredUserId(), new UserId(id), cancellationToken);
			User operatorUser = await userRepository.GetByIdAsync(User.GetRequiredUserId(), cancellationToken);
			OperatorHasTotp = operatorUser.Data.HasTotp;
			Nickname ??= ManagedUser.Data.Nickname.Value;
			return true;
		}
		catch (DomainException)
		{
			return false;
		}
	}
}
