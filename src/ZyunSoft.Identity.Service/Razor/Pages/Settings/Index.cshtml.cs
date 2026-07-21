using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;

using ZyunSoft.Identity.Service.Features.Project;
using ZyunSoft.Identity.Service.Features.User;
using ZyunSoft.Identity.Service.Features.User.AccountDeletion.Exceptions;
using ZyunSoft.Identity.Service.Features.User.Exceptions;
using ZyunSoft.Identity.Service.Features.User.ExternalAccount;
using ZyunSoft.Identity.Service.Features.User.Notifications;
using ZyunSoft.Identity.Service.Features.User.Notifications.Exceptions;
using ZyunSoft.Identity.Service.Features.User.TwoFactorAuthentication;
using ZyunSoft.Identity.Service.Features.User.TwoFactorAuthentication.Exceptions;
using ZyunSoft.Identity.Service.Razor.Configuration.Authentication;
using ZyunSoft.Identity.Service.Razor.Constants;
using ZyunSoft.Identity.Service.Razor.Mapping;
using ZyunSoft.Identity.Service.Razor.Middlewares.Authentication;
using ZyunSoft.Identity.Service.Razor.Pages.Settings.Resources;
using ZyunSoft.Identity.Service.Razor.Services.AuthFlow;
using ZyunSoft.Identity.Service.Razor.Services.ClientIpAddress;
using ZyunSoft.Identity.Service.Razor.Services.ExternalAuthentication;
using ZyunSoft.Identity.Service.SharedKernel.Enums;
using ZyunSoft.Identity.Service.SharedKernel.Exceptions;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;
using ZyunSoft.Identity.Service.Workflows.AuthFlow.Provider;
using ZyunSoft.Identity.Service.Workflows.UserAccountManagement;
using ZyunSoft.Identity.Service.Workflows.UserProviderManagement;

using AuthFlowAggregate = ZyunSoft.Identity.Service.Features.AuthFlow.AuthFlow;

namespace ZyunSoft.Identity.Service.Razor.Pages.Settings;

/// <summary>
/// Відображає налаштування безпеки поточного користувача.
/// </summary>
[Authorize(AuthenticationSchemes = AuthenticationDefaults.Scheme)]
public sealed class IndexModel(
	UserTotpAuthentication userTotpAuthentication,
	UserRepository userRepository,
	ProjectRepository projectRepository,
	IOptions<AuthenticationEnvironmentOptions> authenticationOptions,
	StartAddProviderWorkflow startAddProviderWorkflow,
	UserProviderManagementWorkflow userProviderManagementWorkflow,
	ClientIpAddressService clientIpAddressService,
	AuthFlowBrowserContext authFlowBrowserContext,
	ExternalAuthenticationProviders externalAuthenticationProviders,
	UserNotificationSubscriptionManager notificationSubscriptionManager,
	DeleteUserAccountWorkflow deleteUserAccountWorkflow,
	IStringLocalizer<SettingsResource> localizer) : PageModel
{
	/// <summary>
	/// Чи увімкнено TOTP для поточного користувача.
	/// </summary>
	public bool HasTotp { get; private set; }

	/// <summary>
	/// Ім'я поточного користувача.
	/// </summary>
	public string Nickname { get; private set; } = string.Empty;

	/// <summary>
	/// Підключені способи входу користувача.
	/// </summary>
	public IReadOnlyCollection<UserExternalAccount> ExternalAccounts { get; private set; } = [];

	/// <summary>
	/// Чи є хоча б один доступний, але ще не підключений спосіб входу.
	/// </summary>
	public bool CanAddProvider { get; private set; }

	/// <summary>Чи можна надсилати сповіщення через прив'язаний Telegram.</summary>
	public bool TelegramNotificationsAvailable { get; private set; }

	/// <summary>Чи ввімкнені Telegram-сповіщення про нові сесії.</summary>
	[BindProperty]
	public bool TelegramSessionCreatedNotifications { get; set; }

	/// <summary>Провайдер, відв'язування якого зараз підтверджується.</summary>
	public Provider? ProviderPendingRemoval { get; private set; }

	/// <summary>Ідентифікатор зовнішнього акаунта, відв'язування якого підтверджується.</summary>
	public string? ProviderIdPendingRemoval { get; private set; }

	/// <summary>Код TOTP для підтвердження відв'язування способу входу.</summary>
	[BindProperty]
	public string? RemoveProviderTotpCode { get; set; }

	/// <summary>
	/// Тимчасовий ключ TOTP до моменту підтвердження.
	/// </summary>
	[BindProperty]
	public string? PendingTotpSecret { get; set; }

	/// <summary>
	/// Стандартне посилання для додавання TOTP у застосунок.
	/// </summary>
	public Uri? PendingTotpUri { get; private set; }

	/// <summary>
	/// Код із застосунку-автентифікатора.
	/// </summary>
	[BindProperty]
	public string? TotpCode { get; set; }

	/// <summary>
	/// Ім'я користувача для підтвердження видалення облікового запису.
	/// </summary>
	[BindProperty]
	public string? DeleteAccountNickname { get; set; }

	/// <summary>
	/// Код TOTP для підтвердження видалення облікового запису.
	/// </summary>
	[BindProperty]
	public string? DeleteAccountTotpCode { get; set; }

	/// <summary>
	/// Одноразове повідомлення про успішну дію.
	/// </summary>
	[TempData]
	public string? SuccessMessage { get; set; }

	/// <summary>
	/// Завантажує налаштування безпеки.
	/// </summary>
	/// <param name="cancellationToken">Токен скасування операції.</param>
	/// <returns>Завдання відображення.</returns>
	public async Task OnGetAsync(CancellationToken cancellationToken)
	{
		await LoadAsync(cancellationToken);
	}

	/// <summary>
	/// Починає налаштування TOTP.
	/// </summary>
	/// <param name="cancellationToken">Токен скасування операції.</param>
	/// <returns>Результат запиту.</returns>
	public async Task<IActionResult> OnPostStartTotpAsync(CancellationToken cancellationToken)
	{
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
			await LoadAsync(cancellationToken);
			return Page();
		}
	}

	/// <summary>
	/// Підтверджує та вмикає TOTP.
	/// </summary>
	/// <param name="cancellationToken">Токен скасування операції.</param>
	/// <returns>Результат запиту.</returns>
	public async Task<IActionResult> OnPostEnableTotpAsync(CancellationToken cancellationToken)
	{
		try
		{
			await userTotpAuthentication.EnableAsync(
				User.GetRequiredUserId(),
				PendingTotpSecret ?? string.Empty,
				new TotpCode(TotpCode ?? string.Empty),
				cancellationToken);
			SuccessMessage = localizer["TotpEnabled"].Value;
			return RedirectToPage();
		}
		catch (DomainException exception)
		{
			ModelState.AddModelError(string.Empty, TotpErrorMessageMapper.Map(exception, localizer));
			await LoadAsync(cancellationToken);
			await RestorePendingTotpUriAsync(cancellationToken);
			return Page();
		}
	}

	/// <summary>
	/// Вимикає TOTP після перевірки коду.
	/// </summary>
	/// <param name="cancellationToken">Токен скасування операції.</param>
	/// <returns>Результат запиту.</returns>
	public async Task<IActionResult> OnPostDisableTotpAsync(CancellationToken cancellationToken)
	{
		try
		{
			await userTotpAuthentication.DisableAsync(
				User.GetRequiredUserId(),
				new TotpCode(TotpCode ?? string.Empty),
				cancellationToken);
			SuccessMessage = localizer["TotpDisabled"].Value;
			return RedirectToPage();
		}
		catch (DomainException exception)
		{
			ModelState.AddModelError(string.Empty, TotpErrorMessageMapper.Map(exception, localizer));
			await LoadAsync(cancellationToken);
			return Page();
		}
	}

	/// <summary>
	/// Починає підключення ще одного способу входу.
	/// </summary>
	/// <param name="cancellationToken">Токен скасування операції.</param>
	/// <returns>Перенаправлення до flow вибору провайдера.</returns>
	public async Task<IActionResult> OnPostStartProviderAsync(CancellationToken cancellationToken)
	{
		await LoadAsync(cancellationToken);
		if (!CanAddProvider)
		{
			return RedirectToPage();
		}

		Project identityProject = await projectRepository.GetByExternalIdAsync(
			new ProjectExternalId(authenticationOptions.Value.ProjectExternalId),
			cancellationToken);
		_ = authFlowBrowserContext.TryGetCredentials(out Guid browserFlowId, out var browserFlowSecret);
		AuthFlowAggregate flow = await startAddProviderWorkflow.ExecuteAsync(
			identityProject.Id,
			User.GetRequiredUserId(),
			clientIpAddressService.GetCurrentIpAddress(),
			browserFlowId == Guid.Empty ? null : browserFlowId,
			browserFlowSecret,
			cancellationToken);
		authFlowBrowserContext.Set(flow);

		return RedirectToPage("/Auth/Flow/Index", new { flowId = flow.Id.Value });
	}

	/// <summary>
	/// Відв'язує спосіб входу та завершує сесії з невиконаними вимогами проєктів.
	/// </summary>
	/// <param name="provider">Провайдер зовнішнього акаунта.</param>
	/// <param name="providerId">Ідентифікатор акаунта у провайдера.</param>
	/// <param name="cancellationToken">Токен скасування операції.</param>
	/// <returns>Результат запиту.</returns>
	public async Task<IActionResult> OnPostRemoveProviderAsync(
		Provider provider,
		string providerId,
		CancellationToken cancellationToken)
	{
		ProviderPendingRemoval = provider;
		ProviderIdPendingRemoval = providerId;
		try
		{
			await userTotpAuthentication.VerifyForAuthenticationAsync(
				User.GetRequiredUserId(),
				RemoveProviderTotpCode,
				cancellationToken);
			var terminatedSessions = await userProviderManagementWorkflow.UnlinkAsync(
				User.GetRequiredUserId(),
				provider,
				providerId,
				cancellationToken);
			SuccessMessage = terminatedSessions == 0
				? localizer["ProviderRemoved"].Value
				: localizer["ProviderRemovedSessionsTerminated", terminatedSessions].Value;
			return RedirectToPage();
		}
		catch (UserLastProviderRemovalException exception)
		{
			ModelState.AddModelError(string.Empty, UserProviderErrorMessageMapper.Map(exception, localizer));
		}
		catch (UserProviderNotLinkedException exception)
		{
			ModelState.AddModelError(string.Empty, UserProviderErrorMessageMapper.Map(exception, localizer));
		}
		catch (TotpCodeInvalidException exception)
		{
			ModelState.AddModelError(
				nameof(RemoveProviderTotpCode),
				TotpErrorMessageMapper.Map(exception, localizer));
		}

		await LoadAsync(cancellationToken);
		return Page();
	}

	/// <summary>Зберігає налаштування користувацьких сповіщень.</summary>
	public async Task<IActionResult> OnPostSaveNotificationsAsync(CancellationToken cancellationToken)
	{
		UserId userId = User.GetRequiredUserId();
		try
		{
			IReadOnlyCollection<UserNotificationSubscription> subscriptions = TelegramSessionCreatedNotifications
				? [new UserNotificationSubscription(
					userId,
					UserNotificationChannel.Telegram,
					UserNotificationType.SessionCreated)]
				: [];
			await notificationSubscriptionManager.UpdateAsync(userId, subscriptions, cancellationToken);
			SuccessMessage = localizer["NotificationsSaved"].Value;
			return RedirectToPage();
		}
		catch (UserNotificationChannelUnavailableException)
		{
			ModelState.AddModelError(string.Empty, localizer["TelegramNotificationsUnavailable"].Value);
		}
		await LoadAsync(cancellationToken);
		return Page();
	}

	/// <summary>
	/// Видаляє поточний обліковий запис після підтвердження іменем та, за потреби, TOTP-кодом.
	/// </summary>
	/// <param name="cancellationToken">Токен скасування операції.</param>
	/// <returns>Перенаправлення на сторінку авторизації або сторінка з помилкою.</returns>
	public async Task<IActionResult> OnPostDeleteAccountAsync(CancellationToken cancellationToken)
	{
		try
		{
			await deleteUserAccountWorkflow.ExecuteAsync(
				User.GetRequiredUserId(),
				DeleteAccountNickname,
				DeleteAccountTotpCode,
				cancellationToken);
			DeleteSessionCookie();
			return RedirectToPage("/Auth/Index");
		}
		catch (UserDeletionConfirmationInvalidException exception)
		{
			ModelState.AddModelError(
				nameof(DeleteAccountNickname),
				UserAccountDeletionErrorMessageMapper.Map(exception, localizer));
		}
		catch (UserOwnsProjectsException exception)
		{
			ModelState.AddModelError(
				nameof(DeleteAccountNickname),
				UserAccountDeletionErrorMessageMapper.Map(exception, localizer));
		}
		catch (TotpCodeInvalidException exception)
		{
			ModelState.AddModelError(
				nameof(DeleteAccountTotpCode),
				UserAccountDeletionErrorMessageMapper.Map(exception, localizer));
		}

		await LoadAsync(cancellationToken);
		return Page();
	}

	private async Task LoadAsync(CancellationToken cancellationToken)
	{
		User user = await userRepository.GetByIdAsync(User.GetRequiredUserId(), cancellationToken);
		HasTotp = user.Data.HasTotp;
		Nickname = user.Data.Nickname.Value;
		ExternalAccounts = user.Data.ExternalAccounts;
		TelegramNotificationsAvailable = user.Data.HasProvider(Provider.Telegram);
		IReadOnlyCollection<UserNotificationSubscription> subscriptions =
			await notificationSubscriptionManager.GetAsync(user.Id, cancellationToken);
		TelegramSessionCreatedNotifications = subscriptions.Any(subscription =>
			subscription.Channel == UserNotificationChannel.Telegram
			&& subscription.Type == UserNotificationType.SessionCreated);
		Provider connectedProviders = user.Data.ToProviderMask();
		CanAddProvider = GetSupportedProviders().Any(provider =>
			externalAuthenticationProviders.IsConfigured(provider)
			&& !connectedProviders.HasFlag(provider));
	}

	private async Task RestorePendingTotpUriAsync(CancellationToken cancellationToken)
	{
		if (HasTotp || string.IsNullOrWhiteSpace(PendingTotpSecret))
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

	private static IReadOnlyCollection<Provider> GetSupportedProviders()
	{
		return [Provider.Discord, Provider.Telegram, Provider.Google];
	}

	private void DeleteSessionCookie()
	{
		CookieOptions options = new()
		{
			HttpOnly = true,
			IsEssential = true,
			Path = "/",
			SameSite = SameSiteMode.Lax,
			Secure = true
		};

		Response.Cookies.Delete(AuthenticationCookieNames.Session, options);
	}
}
