using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;

using ZyunSoft.Identity.Service.Application.Context;
using ZyunSoft.Identity.Service.Application.Features.User.Services;
using ZyunSoft.Identity.Service.Application.Services;
using ZyunSoft.Identity.Service.Domain.AuthFlow;
using ZyunSoft.Identity.Service.Domain.AuthFlow.Enums;
using ZyunSoft.Identity.Service.Domain.AuthFlow.ValueObjects.Secret;
using ZyunSoft.Identity.Service.Domain.Project;
using ZyunSoft.Identity.Service.Domain.Project.ValueObjects.RequiredProviders;
using ZyunSoft.Identity.Service.Domain.Session;
using ZyunSoft.Identity.Service.Domain.Shared.Enums;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.AuthFlowId;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.IpAddress;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.Nickname;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.Nickname.Exceptions;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.ProjectExternalId;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.ProviderIdentity;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.SecretHash;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.UserId;
using ZyunSoft.Identity.Service.Domain.User;
using ZyunSoft.Identity.Service.Infrastructure.Configuration.Authentication;
using ZyunSoft.Identity.Service.Presentation.Razor.Constants;
using ZyunSoft.Identity.Service.Presentation.Razor.Enums;
using ZyunSoft.Identity.Service.Presentation.Razor.Mapping;
using ZyunSoft.Identity.Service.Presentation.Razor.Models;
using ZyunSoft.Identity.Service.Presentation.Razor.Services;
using ZyunSoft.Identity.Service.Presentation.Razor.Services.SignInMethod;

namespace ZyunSoft.Identity.Service.Presentation.Razor.Pages.Auth;

/// <summary>
/// Модель сторінки авторизації.
/// </summary>
[AllowAnonymous]
public sealed class IndexModel(
	ProjectRepository projectRepository,
	AuthFlowRepository authFlowRepository,
	UserRepository userRepository,
	SessionRepository sessionRepository,
	ISecretHashService secretHashService,
	UserNicknameReservationService userNicknameReservationService,
	IClientIpAddressService clientIpAddressService,
	ICurrentLanguageContext currentLanguageContext,
	SignInMethodService signInMethodService,
	IOptions<AuthenticationEnvironmentOptions> authenticationEnvironmentOptions) : PageModel
{
	/// <summary>
	/// Поточний стан auth flow.
	/// </summary>
	public AuthFlowState FlowType { get; private set; } = AuthFlowState.Authentication;
	/// <summary>
	/// Ідентифікатор поточного auth flow.
	/// </summary>
	public Guid? Uuid { get; private set; }
	/// <summary>
	/// Поточний користувач, якщо він уже визначений.
	/// </summary>
	public User? CurrentUser { get; private set; }
	/// <summary>
	/// Поточний nickname.
	/// </summary>
	public string? Nickname { get; private set; }
	/// <summary>
	/// Код підтвердження.
	/// </summary>
	public string? ConfirmationCode { get; private set; }
	/// <summary>
	/// Код останньої помилки валідації.
	/// </summary>
	public string? ErrorCode { get; private set; }
	/// <summary>
	/// Текст помилки nickname, якщо вона є.
	/// </summary>
	public string? NicknameErrorMessage => AuthErrorMessageMapper.MapNickname(ErrorCode);
	/// <summary>
	/// Показує, чи є помилка nickname.
	/// </summary>
	public bool HasNicknameError => NicknameErrorMessage is not null;
	/// <summary>
	/// Текст помилки підтвердження, якщо вона є.
	/// </summary>
	public string? ConfirmationErrorMessage => AuthErrorMessageMapper.MapConfirmation(ErrorCode);
	/// <summary>
	/// Показує, чи є помилка підтвердження.
	/// </summary>
	public bool HasConfirmationError => ConfirmationErrorMessage is not null;
	/// <summary>
	/// Показує, чи ввімкнено двофакторну перевірку.
	/// </summary>
	public bool IsTwoFactorEnabled { get; private set; }
	/// <summary>
	/// Доступні способи входу.
	/// </summary>
	public IReadOnlyList<SignInMethodViewModel> SignInMethods { get; private set; } = [];
	/// <summary>
	/// Поточний проєкт для auth flow.
	/// </summary>
	public Project? CurrentProject { get; private set; }
	/// <summary>
	/// Поточна мова відображення.
	/// </summary>
	public Language CurrentLanguage { get; } = currentLanguageContext.Current;

	/// <summary>
	/// Відображає сторінку авторизації.
	/// </summary>
	public async Task<IActionResult> OnGetAsync(
		Guid? uuid = null,
		string? nickname = null,
		string? code = null,
		bool? twofa = null,
		string? error = null,
		CancellationToken cancellationToken = default)
	{
		var isAuthenticated = await IsAuthenticatedAsync();
		if (uuid is null && isAuthenticated)
		{
			return Redirect("/");
		}

		SetState(
			nickname: nickname,
			confirmationCode: code,
			errorCode: error,
			isTwoFactorEnabled: twofa ?? false);

		return await ExecuteWithAuthFlowAsync(
			uuid,
			async (authFlow, token) =>
			{
				if (isAuthenticated
					&& CurrentProject?.Data.ExternalId.Value == authenticationEnvironmentOptions.Value.ProjectExternalId)
				{
					await ReleaseReservedNicknameIfNeededAsync(authFlow, token);
					await authFlowRepository.DeleteAsync(authFlow.Id, token);
					return Redirect("/");
				}

				if (authFlow.Data.Status == AuthFlowStatus.Cancelled)
				{
					SetState(
						flowType: AuthFlowState.Cancelled,
						uuid: authFlow.Id.Value,
						currentUser: null,
						nickname: authFlow.Data.Nickname?.Value ?? Nickname,
						signInMethods: [],
						currentProject: CurrentProject);
					await authFlowRepository.DeleteAsync(authFlow.Id, token);
					return Page();
				}

				return await ApplyAuthFlowAsync(authFlow, token);
			},
			cancellationToken);
	}

	/// <summary>
	/// Починає реєстрацію.
	/// </summary>
	public async Task<IActionResult> OnPostStartRegistrationAsync(
		Guid? uuid,
		string nickname,
		CancellationToken cancellationToken = default)
	{
		SetState(
			nickname: nickname,
			isTwoFactorEnabled: false);

		return await ExecuteWithAuthFlowAsync(
			uuid,
			async (authFlow, token) =>
			{
				PageResult ReturnNicknameError(string currentNickname, string currentErrorCode)
				{
					SetState(
						flowType: AuthFlowState.Authentication,
						uuid: authFlow.Id.Value,
						nickname: currentNickname,
						errorCode: currentErrorCode,
						signInMethods: signInMethodService.Build(CurrentProject!, authFlow, null),
						currentProject: CurrentProject);
					return Page();
				}

				try
				{
					Nickname nicknameValue = new(nickname);
					var nicknameTaken = await userNicknameReservationService.IsTakenAsync(nicknameValue, token);
					if (nicknameTaken)
					{
						return ReturnNicknameError(nicknameValue.Value, AuthErrorCodes.NicknameTaken);
					}

					authFlow.PrepareRegistration(nicknameValue);
					_ = await authFlowRepository.SaveAsync(authFlow.Data, authFlow.Id, token);

					TimeSpan timeToLive = authFlow.Data.ExpiresAt - DateTimeOffset.UtcNow;
					var reserved = await userNicknameReservationService.TryReserveAsync(
						nicknameValue,
						authFlow.Id.Value,
						timeToLive,
						token);
					if (!reserved)
					{
						authFlow.PrepareAuthentication();
						_ = await authFlowRepository.SaveAsync(authFlow.Data, authFlow.Id, token);
						return ReturnNicknameError(nicknameValue.Value, AuthErrorCodes.NicknameTaken);
					}

					return Redirect($"/auth/{authFlow.Id.Value:D}");
				}
				catch (NicknameEmptyException)
				{
					return ReturnNicknameError(nickname, AuthErrorCodes.NicknameEmpty);
				}
				catch (NicknameTooShortException)
				{
					return ReturnNicknameError(nickname, AuthErrorCodes.NicknameTooShort);
				}
				catch (NicknameTooLongException)
				{
					return ReturnNicknameError(nickname, AuthErrorCodes.NicknameTooLong);
				}
				catch (NicknameInvalidCharactersException)
				{
					return ReturnNicknameError(nickname, AuthErrorCodes.NicknameInvalid);
				}
			},
			cancellationToken);
	}

	/// <summary>
	/// Повертає auth flow у стан авторизації.
	/// </summary>
	public async Task<IActionResult> OnPostReturnToAuthenticationAsync(
		Guid? uuid,
		CancellationToken cancellationToken = default)
	{
		return await ExecuteWithAuthFlowAsync(
			uuid,
			async (authFlow, token) =>
			{
				await ReleaseReservedNicknameIfNeededAsync(authFlow, token);

				authFlow.PrepareAuthentication();
				_ = await authFlowRepository.SaveAsync(authFlow.Data, authFlow.Id, token);

				return Redirect($"/auth/{authFlow.Id.Value:D}");
			},
			cancellationToken,
			() => Redirect("/auth"));
	}

	/// <summary>
	/// Скасовує auth flow.
	/// </summary>
	public async Task<IActionResult> OnPostCancelAuthFlowAsync(
		Guid? uuid,
		CancellationToken cancellationToken = default)
	{
		return await ExecuteWithAuthFlowAsync(
			uuid,
			async (authFlow, token) =>
			{
				await ReleaseReservedNicknameIfNeededAsync(authFlow, token);

				authFlow.Cancel();
				_ = await authFlowRepository.SaveAsync(authFlow.Data, authFlow.Id, token);
				return Redirect($"/auth/{authFlow.Id.Value:D}");
			},
			cancellationToken,
			() => Redirect("/auth"));
	}

	/// <summary>
	/// Підтверджує поточний auth flow.
	/// </summary>
	public async Task<IActionResult> OnPostConfirmAsync(
		Guid? uuid,
		string? code = null,
		CancellationToken cancellationToken = default)
	{
		SetState(
			confirmationCode: code);

		return await ExecuteWithAuthFlowAsync(
			uuid,
			async (authFlow, token) =>
			{
				if (authFlow.Data.Status is not AuthFlowStatus.Succeeded)
				{
					return await ApplyAuthFlowAsync(authFlow, token);
				}

				await ApplySucceededAuthFlowAsync(authFlow, token);

				if (FlowType is AuthFlowState.LinkRequired)
				{
					return Page();
				}

				Project currentProject = CurrentProject!;
				UserId userId = authFlow.Data.UserId!;
				ProviderIdentity providerIdentity = authFlow.Data.ProviderIdentity!;

				var secret = AuthFlowSecret.NewSecret().Value;
				var secretHash = secretHashService.Create(secret);
				Session session = Session.Create(
					userId,
					currentProject.Id,
					providerIdentity.Provider,
					new SecretHash(secretHash));

				_ = await sessionRepository.SaveAsync(session.Data, session.Id, cancellationToken);

				if (currentProject.Data.ExternalId.Value == authenticationEnvironmentOptions.Value.ProjectExternalId)
				{
					authFlow.Confirm();
					_ = await authFlowRepository.SaveAsync(authFlow.Data, authFlow.Id, token);

					CookieOptions options = new()
					{
						Expires = session.Data.ExpiresAt,
						HttpOnly = true,
						SameSite = SameSiteMode.Lax,
						Secure = Request.IsHttps,
						Path = "/",
						IsEssential = true
					};

					Response.Cookies.Append(AuthenticationCookieNames.SessionId, session.Id.Value.ToString(), options);
					Response.Cookies.Append(AuthenticationCookieNames.SessionSecret, secret, options);

					return Redirect("/");
				}

				authFlow.Confirm();
				_ = await authFlowRepository.SaveAsync(authFlow.Data, authFlow.Id, token);

				return Redirect($"/auth/{authFlow.Id.Value:D}");
			},
			cancellationToken);
	}

	private async Task<AuthFlow?> GetAuthFlowAsync(Guid? uuid, CancellationToken cancellationToken)
	{
		if (uuid.HasValue)
		{
			AuthFlow? authFlowById = await authFlowRepository.FindByIdAsync(
				new AuthFlowId(uuid.Value),
				cancellationToken);
			if (authFlowById is null)
			{
				return null;
			}

			CurrentProject = await projectRepository.GetByIdAsync(authFlowById.Data.ProjectId, cancellationToken);
			SetState(
				currentProject: CurrentProject,
				nickname: authFlowById.Data.Nickname?.Value);

			return authFlowById;
		}

		IpAddress ipAddress = clientIpAddressService.GetCurrentIpAddress();
		CurrentProject = await projectRepository.GetByExternalIdAsync(
			new ProjectExternalId(authenticationEnvironmentOptions.Value.ProjectExternalId),
			cancellationToken);

		AuthFlow? existingAuthFlow = await authFlowRepository.FindByIpAndProjectIdAsync(
			ipAddress,
			CurrentProject.Id,
			cancellationToken);
		if (existingAuthFlow is not null)
		{
			return existingAuthFlow;
		}

		AuthFlow createdAuthFlow = AuthFlow.CreateAuthentication(CurrentProject.Id, ipAddress);
		_ = await authFlowRepository.SaveAsync(createdAuthFlow.Data, createdAuthFlow.Id, cancellationToken);
		return createdAuthFlow;
	}

	private async Task<PageResult> ApplyAuthFlowAsync(AuthFlow authFlow, CancellationToken cancellationToken)
	{
		ArgumentNullException.ThrowIfNull(authFlow);

		User? currentUser = authFlow.Data.UserId is null
			? null
			: await userRepository.GetByIdAsync(authFlow.Data.UserId, cancellationToken);

		if (authFlow.Data.Status == AuthFlowStatus.Succeeded)
		{
			await ApplySucceededAuthFlowAsync(authFlow, cancellationToken);
			return Page();
		}

		SetState(
			flowType: AuthFlowStateMapper.Map(authFlow),
			uuid: authFlow.Id.Value,
			currentUser: currentUser,
			nickname: authFlow.Data.Nickname?.Value
				?? currentUser?.Data.Nickname.Value
				?? Nickname,
			signInMethods: signInMethodService.Build(CurrentProject!, authFlow, currentUser),
			currentProject: CurrentProject);

		return Page();
	}

	private async Task ApplySucceededAuthFlowAsync(AuthFlow authFlow, CancellationToken cancellationToken)
	{
		ArgumentNullException.ThrowIfNull(authFlow);

		Project currentProject = CurrentProject!;

		void ApplyReadyState(AuthFlowState nextFlowType, User? user)
		{
			SetState(
				flowType: nextFlowType,
				uuid: authFlow.Id.Value,
				currentUser: user,
				nickname: authFlow.Data.Nickname?.Value ?? user?.Data.Nickname.Value ?? Nickname,
				signInMethods: signInMethodService.Build(currentProject, authFlow, user),
				currentProject: currentProject);
		}

		if (authFlow.Data.UserId is null)
		{
			ApplyReadyState(AuthFlowState.Confirm, null);
			_ = await authFlowRepository.SaveAsync(authFlow.Data, authFlow.Id, cancellationToken);
			return;
		}

		User user = await userRepository.GetByIdAsync(authFlow.Data.UserId, cancellationToken);

		ProjectRequiredProviders requiredProviders = currentProject.Data.RequiredProviders;
		Provider connectedProviders = user.Data.ToProviderMask();
		if (requiredProviders.HasAnyMissing(connectedProviders))
		{
			ProviderIdentity providerIdentity = authFlow.Data.ProviderIdentity!;

			authFlow.PrepareAddProvider(user.Id, providerIdentity);
			ApplyReadyState(AuthFlowState.LinkRequired, user);
			_ = await authFlowRepository.SaveAsync(authFlow.Data, authFlow.Id, cancellationToken);
			return;
		}

		ApplyReadyState(
			AuthFlowState.Confirm,
			user);
		_ = await authFlowRepository.SaveAsync(authFlow.Data, authFlow.Id, cancellationToken);
	}

	private async Task ReleaseReservedNicknameIfNeededAsync(AuthFlow authFlow, CancellationToken cancellationToken)
	{
		ArgumentNullException.ThrowIfNull(authFlow);

		if (authFlow.Data.Status is not (AuthFlowStatus.Pending or AuthFlowStatus.Succeeded))
		{
			return;
		}

		Nickname? reservedNickname = authFlow.Data.Nickname;
		if (reservedNickname is null)
		{
			return;
		}

		_ = await userNicknameReservationService.ReleaseAsync(
			reservedNickname,
			authFlow.Id.Value,
			cancellationToken);
	}

	private void SetState(
		AuthFlowState flowType = AuthFlowState.Authentication,
		Guid? uuid = null,
		User? currentUser = null,
		string? nickname = null,
		string? confirmationCode = null,
		string? errorCode = null,
		bool isTwoFactorEnabled = false,
		IReadOnlyList<SignInMethodViewModel>? signInMethods = null,
		Project? currentProject = null)
	{
		FlowType = flowType;
		Uuid = uuid;
		CurrentUser = currentUser;
		Nickname = nickname;
		ConfirmationCode = confirmationCode;
		ErrorCode = errorCode;
		IsTwoFactorEnabled = isTwoFactorEnabled;
		SignInMethods = signInMethods ?? [];
		CurrentProject = currentProject;
	}

	private async Task<IActionResult> ExecuteWithAuthFlowAsync(
		Guid? uuid,
		Func<AuthFlow, CancellationToken, Task<IActionResult>> onFound,
		CancellationToken cancellationToken,
		Func<IActionResult>? onMissing = null)
	{
		AuthFlow? authFlow = await GetAuthFlowAsync(uuid, cancellationToken);
		if (authFlow is null)
		{
			SetState(flowType: AuthFlowState.Missing, uuid: null);
			return onMissing?.Invoke() ?? Page();
		}

		if (authFlow.Data.Status is AuthFlowStatus.Pending or AuthFlowStatus.Succeeded
			&& DateTimeOffset.UtcNow < authFlow.Data.ExpiresAt)
		{
			await authFlowRepository.RenewAsync(authFlow, cancellationToken);

			Nickname? reservedNickname = authFlow.Data.Nickname;
			if (reservedNickname is not null)
			{
				TimeSpan timeToLive = authFlow.Data.ExpiresAt - DateTimeOffset.UtcNow;
				if (timeToLive > TimeSpan.Zero)
				{
					_ = await userNicknameReservationService.RenewAsync(
						reservedNickname,
						authFlow.Id.Value,
						timeToLive,
						cancellationToken);
				}
			}
		}

		return await onFound(authFlow, cancellationToken);
	}

	private async Task<bool> IsAuthenticatedAsync()
	{
		AuthenticateResult authenticateResult = await HttpContext.AuthenticateAsync(AuthenticationDefaults.Scheme);
		return authenticateResult.Succeeded;
	}
}
