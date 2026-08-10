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
using ZyunSoft.Identity.Service.Http.Discord;
using ZyunSoft.Identity.Service.Razor.Configuration.Authentication;
using ZyunSoft.Identity.Service.Razor.Constants;
using ZyunSoft.Identity.Service.Razor.Mapping;
using ZyunSoft.Identity.Service.Razor.Middlewares.Authentication;
using ZyunSoft.Identity.Service.Razor.Pages.Auth.Resources;
using ZyunSoft.Identity.Service.Razor.Pages.Settings.Resources;
using ZyunSoft.Identity.Service.Razor.Services.AuthFlow;
using ZyunSoft.Identity.Service.Razor.Services.ClientIpAddress;
using ZyunSoft.Identity.Service.Razor.Services.ExternalAuthentication;
using ZyunSoft.Identity.Service.SharedKernel.Enums;
using ZyunSoft.Identity.Service.SharedKernel.Exceptions;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.Nickname;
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
	UserTwoFactorAuthenticationWorkflow userTwoFactorAuthenticationWorkflow,
	UserRepository userRepository,
	ProjectRepository projectRepository,
	IOptions<AuthenticationEnvironmentOptions> authenticationOptions,
	StartAddProviderWorkflow startAddProviderWorkflow,
	UserProviderManagementWorkflow userProviderManagementWorkflow,
	ClientIpAddressService clientIpAddressService,
	AuthFlowBrowserContext authFlowBrowserContext,
	ExternalAuthenticationStateService externalAuthenticationStateService,
	ExternalAuthenticationProviders externalAuthenticationProviders,
	UserNotificationSubscriptionManager notificationSubscriptionManager,
	DiscordBotClient discordBotClient,
	DeleteUserAccountWorkflow deleteUserAccountWorkflow,
	ChangeOwnNicknameWorkflow changeOwnNicknameWorkflow,
	IStringLocalizer<AuthResource> authLocalizer,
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

	/// <summary>Новий нікнейм поточного користувача.</summary>
	[BindProperty]
	public string? NewNickname { get; set; }

	/// <summary>Код TOTP для підтвердження зміни нікнейма.</summary>
	[BindProperty]
	public string? NicknameTotpCode { get; set; }

	/// <summary>
	/// Доступні способи входу та їхній стан для поточного користувача.
	/// </summary>
	public IReadOnlyCollection<ProviderSettingsStatus> Providers { get; private set; } = [];

	/// <summary>Чи можна надсилати сповіщення через прив'язаний Telegram.</summary>
	public bool TelegramNotificationsAvailable { get; private set; }

	/// <summary>Чи вибрано Telegram каналом для надсилання сповіщень.</summary>
	[BindProperty]
	public bool TelegramNotificationsEnabled { get; set; }

	/// <summary>Чи можна надсилати сповіщення через прив'язаний Discord.</summary>
	public bool DiscordNotificationsAvailable { get; private set; }

	/// <summary>Чи вибрано Discord каналом для надсилання сповіщень.</summary>
	[BindProperty]
	public bool DiscordNotificationsEnabled { get; set; }

	/// <summary>Чи ввімкнені Telegram-сповіщення про нові сесії.</summary>
	[BindProperty]
	public bool TelegramSessionCreatedNotifications { get; set; }

	/// <summary>Чи ввімкнені Telegram-сповіщення про зміну способів входу.</summary>
	[BindProperty]
	public bool TelegramProviderChangedNotifications { get; set; }

	/// <summary>Чи увімкнені Telegram-сповіщення про адресні запити авторизації.</summary>
	[BindProperty]
	public bool TelegramAuthorizationRequestNotifications { get; set; }

	/// <summary>Код TOTP для підтвердження зміни налаштувань сповіщень.</summary>
	[BindProperty]
	public string? NotificationTotpCode { get; set; }

	/// <summary>Провайдер, відв'язування якого зараз підтверджується.</summary>
	public Provider? ProviderPendingRemoval { get; private set; }

	/// <summary>Ідентифікатор зовнішнього акаунта, відв'язування якого підтверджується.</summary>
	public string? ProviderIdPendingRemoval { get; private set; }

	/// <summary>Провайдер, підключення якого зараз підтверджується.</summary>
	public Provider? ProviderPendingAddition { get; private set; }

	/// <summary>Код TOTP для підтвердження відв'язування способу входу.</summary>
	[BindProperty]
	public string? RemoveProviderTotpCode { get; set; }

	/// <summary>Код TOTP для підтвердження додавання способу входу.</summary>
	[BindProperty]
	public string? AddProviderTotpCode { get; set; }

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
	/// Одноразове повідомлення про невдалу дію.
	/// </summary>
	[TempData]
	public string? ErrorMessage { get; set; }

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
		ResetFlashMessages();
		try
		{
			TotpSetup setup = await userTotpAuthentication.BeginSetupAsync(User.GetRequiredUserId(), cancellationToken);
			PendingTotpSecret = setup.Secret;
			PendingTotpUri = setup.Uri;
			return Page();
		}
		catch (DomainException exception)
		{
			ErrorMessage = TotpErrorMessageMapper.Map(exception, localizer);
			ModelState.AddModelError(string.Empty, ErrorMessage);
			ClearModalInputValues();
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
		ResetFlashMessages();
		try
		{
			await userTwoFactorAuthenticationWorkflow.EnableAsync(
				User.GetRequiredUserId(),
				PendingTotpSecret ?? string.Empty,
				new TotpCode(TotpCode ?? string.Empty),
				cancellationToken);
			SuccessMessage = localizer["TotpEnabled"].Value;
			return RedirectToPage();
		}
		catch (DomainException exception)
		{
			ErrorMessage = TotpErrorMessageMapper.Map(exception, localizer);
			ModelState.AddModelError(string.Empty, ErrorMessage);
			ClearModalInputValues();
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
		ResetFlashMessages();
		try
		{
			await userTwoFactorAuthenticationWorkflow.DisableAsync(
				User.GetRequiredUserId(),
				new TotpCode(TotpCode ?? string.Empty),
				cancellationToken);
			SuccessMessage = localizer["TotpDisabled"].Value;
			return RedirectToPage();
		}
		catch (DomainException exception)
		{
			ErrorMessage = TotpErrorMessageMapper.Map(exception, localizer);
			ModelState.AddModelError(string.Empty, ErrorMessage);
			ClearModalInputValues();
			await LoadAsync(cancellationToken);
			return Page();
		}
	}

	/// <summary>
	/// Починає підключення ще одного способу входу.
	/// </summary>
	/// <param name="cancellationToken">Токен скасування операції.</param>
	/// <param name="provider">Провайдер, який потрібно підключити.</param>
	/// <returns>Перенаправлення безпосередньо до OAuth-провайдера.</returns>
	public async Task<IActionResult> OnPostStartProviderAsync(Provider provider, CancellationToken cancellationToken)
	{
		ResetFlashMessages();
		ProviderPendingAddition = provider;
		await LoadAsync(cancellationToken);
		ProviderSettingsStatus? providerStatus = Providers.SingleOrDefault(status => status.Provider == provider);
		if (providerStatus is null || !providerStatus.IsConfigured || providerStatus.IsLinked)
		{
			return BadRequest();
		}

		try
		{
			await userTotpAuthentication.VerifyForAuthenticationAsync(
				User.GetRequiredUserId(),
				AddProviderTotpCode,
				cancellationToken);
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

			ExternalAuthenticationProvider externalProvider = externalAuthenticationProviders.Get(provider);
			ExternalAuthenticationRequest request = await externalAuthenticationStateService.CreateAsync(
				flow.Id.Value,
				provider,
				cancellationToken);
			return Redirect(externalProvider.CreateAuthorizationUri(request, GetCallbackUri(provider)).AbsoluteUri);
		}
		catch (TotpCodeInvalidException exception)
		{
			ErrorMessage = TotpErrorMessageMapper.Map(exception, localizer);
			ModelState.AddModelError(nameof(AddProviderTotpCode), ErrorMessage);
			ClearModalInputValues();
			return Page();
		}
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
		ResetFlashMessages();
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
			ErrorMessage = UserProviderErrorMessageMapper.Map(exception, localizer);
			ModelState.AddModelError(string.Empty, ErrorMessage);
		}
		catch (UserProviderNotLinkedException exception)
		{
			ErrorMessage = UserProviderErrorMessageMapper.Map(exception, localizer);
			ModelState.AddModelError(string.Empty, ErrorMessage);
		}
		catch (TotpCodeInvalidException exception)
		{
			ErrorMessage = TotpErrorMessageMapper.Map(exception, localizer);
			ModelState.AddModelError(
				nameof(RemoveProviderTotpCode),
				ErrorMessage);
		}

		ClearModalInputValues();
		await LoadAsync(cancellationToken);
		return Page();
	}

	/// <summary>Зберігає налаштування користувацьких сповіщень.</summary>
	public async Task<IActionResult> OnPostSaveNotificationsAsync(CancellationToken cancellationToken)
	{
		ResetFlashMessages();
		UserId userId = User.GetRequiredUserId();
		var notificationEventSelected = TelegramSessionCreatedNotifications
			|| TelegramProviderChangedNotifications
			|| TelegramAuthorizationRequestNotifications;
		if (!TelegramNotificationsEnabled && !DiscordNotificationsEnabled && notificationEventSelected)
		{
			var sessionCreatedNotifications = TelegramSessionCreatedNotifications;
			var providerChangedNotifications = TelegramProviderChangedNotifications;
			var authorizationRequestNotifications = TelegramAuthorizationRequestNotifications;
			ErrorMessage = localizer["NotificationChannelRequired"].Value;
			ModelState.AddModelError(string.Empty, ErrorMessage);
			ClearModalInputValues();
			await LoadAsync(cancellationToken);
			TelegramNotificationsEnabled = false;
			DiscordNotificationsEnabled = false;
			TelegramSessionCreatedNotifications = sessionCreatedNotifications;
			TelegramProviderChangedNotifications = providerChangedNotifications;
			TelegramAuthorizationRequestNotifications = authorizationRequestNotifications;
			return Page();
		}

		try
		{
			await userTotpAuthentication.VerifyForAuthenticationAsync(
				userId,
				NotificationTotpCode,
				cancellationToken);

			if (DiscordNotificationsEnabled && notificationEventSelected)
			{
				User discordUser = await userRepository.GetByIdAsync(userId, cancellationToken);
				UserExternalAccount? discordAccount = discordUser.Data.FindExternalAccount(Provider.Discord);
				if (discordAccount is null
					|| !await discordBotClient.CanOpenDirectMessageAsync(
						discordAccount.ProviderIdentity.ProviderId,
						cancellationToken))
				{
					throw new DiscordNotificationChannelUnavailableException();
				}
			}

			List<UserNotificationSubscription> subscriptions = [];
			UserNotificationChannel[] channels = [
				.. TelegramNotificationsEnabled ? [UserNotificationChannel.Telegram] : Array.Empty<UserNotificationChannel>(),
				.. DiscordNotificationsEnabled ? [UserNotificationChannel.Discord] : Array.Empty<UserNotificationChannel>()
			];
			foreach (UserNotificationChannel channel in channels)
			{
				if (TelegramSessionCreatedNotifications)
				{
					subscriptions.Add(new(userId, channel, UserNotificationType.SessionCreated));
				}

				if (TelegramProviderChangedNotifications)
				{
					subscriptions.Add(new(userId, channel, UserNotificationType.ProviderLinked));
					subscriptions.Add(new(userId, channel, UserNotificationType.ProviderUnlinked));
				}
				if (TelegramAuthorizationRequestNotifications)
				{
					subscriptions.Add(new(userId, channel, UserNotificationType.AuthorizationRequestReceived));
				}
			}
			await notificationSubscriptionManager.UpdateAsync(userId, subscriptions, cancellationToken);
			SuccessMessage = localizer["NotificationsSaved"].Value;
			return RedirectToPage();
		}
		catch (UserNotificationChannelUnavailableException)
		{
			ErrorMessage = localizer["TelegramNotificationsUnavailable"].Value;
			ModelState.AddModelError(string.Empty, ErrorMessage);
			ClearModalInputValues();
		}
		catch (DiscordNotificationChannelUnavailableException)
		{
			ErrorMessage = localizer["DiscordNotificationsUnavailable"].Value;
			ModelState.AddModelError(string.Empty, ErrorMessage);
			ClearModalInputValues();
		}
		catch (TotpCodeInvalidException exception)
		{
			ErrorMessage = TotpErrorMessageMapper.Map(exception, localizer);
			ModelState.AddModelError(
				nameof(NotificationTotpCode),
				ErrorMessage);
		}
		ClearModalInputValues();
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
		ResetFlashMessages();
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
			ErrorMessage = UserAccountDeletionErrorMessageMapper.Map(exception, localizer);
			ModelState.AddModelError(
				nameof(DeleteAccountNickname),
				ErrorMessage);
		}
		catch (UserOwnsProjectsException exception)
		{
			ErrorMessage = UserAccountDeletionErrorMessageMapper.Map(exception, localizer);
			ModelState.AddModelError(
				nameof(DeleteAccountNickname),
				ErrorMessage);
		}
		catch (TotpCodeInvalidException exception)
		{
			ErrorMessage = UserAccountDeletionErrorMessageMapper.Map(exception, localizer);
			ModelState.AddModelError(
				nameof(DeleteAccountTotpCode),
				ErrorMessage);
		}

		ClearModalInputValues();
		await LoadAsync(cancellationToken);
		return Page();
	}

	/// <summary>Змінює нікнейм поточного користувача.</summary>
	public async Task<IActionResult> OnPostChangeNicknameAsync(CancellationToken cancellationToken)
	{
		ResetFlashMessages();
		try
		{
			await changeOwnNicknameWorkflow.ExecuteAsync(
				User.GetRequiredUserId(),
				new Nickname(NewNickname ?? string.Empty),
				NicknameTotpCode,
				cancellationToken);
			SuccessMessage = localizer["NicknameSaved"].Value;
			return RedirectToPage();
		}
		catch (DomainException exception)
		{
			if (exception is TotpCodeInvalidException)
			{
				ErrorMessage = localizer["TotpCodeInvalid"].Value;
				ModelState.AddModelError(nameof(NicknameTotpCode), ErrorMessage);
			}
			else
			{
				var message = NicknameErrorMessageMapper.Map(exception, authLocalizer);
				ErrorMessage = message;
				ModelState.AddModelError(nameof(NewNickname), ErrorMessage);
			}
			ClearModalInputValues();
			await LoadAsync(cancellationToken);
			return Page();
		}
	}

	private async Task LoadAsync(CancellationToken cancellationToken)
	{
		User user = await userRepository.GetByIdAsync(User.GetRequiredUserId(), cancellationToken);
		HasTotp = user.Data.HasTotp;
		Nickname = user.Data.Nickname.Value;
		NewNickname ??= user.Data.Nickname.Value;
		Providers = [.. GetSupportedProviders()
			.Select(provider => new ProviderSettingsStatus(
				provider,
				user.Data.ExternalAccounts.FirstOrDefault(account => account.ProviderIdentity.Provider == provider)?.ProviderIdentity.ProviderId,
				externalAuthenticationProviders.IsConfigured(provider)))];
		TelegramNotificationsAvailable = user.Data.HasProvider(Provider.Telegram);
		DiscordNotificationsAvailable = user.Data.HasProvider(Provider.Discord);
		IReadOnlyCollection<UserNotificationSubscription> subscriptions =
			await notificationSubscriptionManager.GetAsync(user.Id, cancellationToken);
		TelegramNotificationsEnabled = subscriptions.Any(subscription =>
			subscription.Channel == UserNotificationChannel.Telegram);
		DiscordNotificationsEnabled = subscriptions.Any(subscription =>
			subscription.Channel == UserNotificationChannel.Discord);
		TelegramSessionCreatedNotifications = subscriptions.Any(subscription =>
			subscription.Channel == UserNotificationChannel.Telegram
			&& subscription.Type == UserNotificationType.SessionCreated);
		TelegramProviderChangedNotifications = subscriptions.Any(subscription =>
			subscription.Channel == UserNotificationChannel.Telegram
			&& subscription.Type == UserNotificationType.ProviderLinked);
		TelegramAuthorizationRequestNotifications = subscriptions.Any(subscription =>
			subscription.Channel == UserNotificationChannel.Telegram
			&& subscription.Type == UserNotificationType.AuthorizationRequestReceived);
	}

	private void ResetFlashMessages()
	{
		SuccessMessage = null;
		ErrorMessage = null;
		_ = TempData.Remove(nameof(SuccessMessage));
		_ = TempData.Remove(nameof(ErrorMessage));
	}

	private void ClearModalInputValues()
	{
		NicknameTotpCode = null;
		NotificationTotpCode = null;
		RemoveProviderTotpCode = null;
		AddProviderTotpCode = null;
		TotpCode = null;
		DeleteAccountNickname = null;
		DeleteAccountTotpCode = null;

		_ = ModelState.Remove(nameof(NicknameTotpCode));
		_ = ModelState.Remove(nameof(NotificationTotpCode));
		_ = ModelState.Remove(nameof(RemoveProviderTotpCode));
		_ = ModelState.Remove(nameof(AddProviderTotpCode));
		_ = ModelState.Remove(nameof(TotpCode));
		_ = ModelState.Remove(nameof(DeleteAccountNickname));
		_ = ModelState.Remove(nameof(DeleteAccountTotpCode));
	}

	private Uri GetCallbackUri(Provider provider)
	{
		var callbackUrl = Url.Page(
			"/Auth/Callback/Index",
			pageHandler: null,
			values: new { providerName = provider.ToString().ToLowerInvariant() },
			protocol: Request.Scheme,
			host: Request.Host.Value,
			fragment: null);

		return new Uri(callbackUrl ?? throw new InvalidOperationException("OAuth callback URL cannot be generated."));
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

/// <summary>Стан одного способу входу в налаштуваннях користувача.</summary>
public sealed record ProviderSettingsStatus(Provider Provider, string? ProviderId, bool IsConfigured)
{
	/// <summary>Чи прив'язано спосіб входу до облікового запису.</summary>
	public bool IsLinked => !string.IsNullOrWhiteSpace(ProviderId);
}
