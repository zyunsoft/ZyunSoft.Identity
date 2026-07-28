using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

using ZyunSoft.Identity.Service.Features.User;
using ZyunSoft.Identity.Service.Features.User.AccountDeletion.Exceptions;
using ZyunSoft.Identity.Service.Features.User.TwoFactorAuthentication.Exceptions;
using ZyunSoft.Identity.Service.Razor.Constants;
using ZyunSoft.Identity.Service.Razor.Middlewares.Authentication;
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
	UserRepository userRepository) : PageModel
{
	/// <summary>Користувач, яким керує оператор.</summary>
	public User? ManagedUser { get; private set; }
	/// <summary>Чи має оператор увімкнену двоетапну перевірку.</summary>
	public bool OperatorHasTotp { get; private set; }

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
			return RedirectToPage(new { id });
		}
		catch (DomainException exception)
		{
			ModelState.AddModelError(exception is TotpCodeInvalidException ? nameof(TotpCode) : nameof(Nickname), exception is TotpCodeInvalidException ? "Вкажіть чинний код із застосунку" : "Не вдалося змінити ім’я користувача");
			_ = await LoadAsync(id, cancellationToken);
			return Page();
		}
	}

	/// <summary>Додає, змінює або відв'язує спосіб входу залежно від переданого ідентифікатора.</summary>
	public async Task<IActionResult> OnPostSetProviderAsync(long id, Provider provider, CancellationToken cancellationToken)
	{
		try
		{
			await userManagementWorkflow.SetProviderAsync(
				User.GetRequiredUserId(),
				new UserId(id),
				provider,
				ProviderId,
				TotpCode,
				cancellationToken);
			return RedirectToPage(new { id });
		}
		catch (DomainException exception)
		{
			PendingProvider = provider;
			ModelState.AddModelError(exception is TotpCodeInvalidException ? nameof(TotpCode) : nameof(ProviderId), exception is TotpCodeInvalidException ? "Вкажіть чинний код із застосунку" : "Не вдалося зберегти спосіб входу");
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
			return RedirectToPage("/Users/Index");
		}
		catch (DomainException exception)
		{
			ModelState.AddModelError(
			exception is TotpCodeInvalidException ? nameof(TotpCode) : nameof(ConfirmationNickname),
			exception is UserDeletionConfirmationInvalidException ? "Введіть точне ім’я користувача для підтвердження" : exception is TotpCodeInvalidException ? "Вкажіть чинний код із застосунку" : "Не вдалося видалити користувача");
			_ = await LoadAsync(id, cancellationToken);
			return Page();
		}
	}

	private async Task<bool> LoadAsync(long id, CancellationToken cancellationToken)
	{
		try
		{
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
