#pragma warning disable CS1591

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;

using ZyunSoft.Identity.Service.Application.Context;
using ZyunSoft.Identity.Service.Application.Features.User.Services;
using ZyunSoft.Identity.Service.Domain.AuthFlow;
using ZyunSoft.Identity.Service.Domain.AuthFlow.Enums;
using ZyunSoft.Identity.Service.Domain.Project;
using ZyunSoft.Identity.Service.Domain.Project.ValueObjects.RequiredProviders;
using ZyunSoft.Identity.Service.Domain.Shared.Enums;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.AuthFlowId;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.IpAddress;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.Nickname;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.Nickname.Exceptions;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.ProjectExternalId;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.ProjectId;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.ProviderIdentity;
using ZyunSoft.Identity.Service.Domain.User;
using ZyunSoft.Identity.Service.Infrastructure.Configuration.Authentication;
using ZyunSoft.Identity.Service.Presentation.Razor.Constants;
using ZyunSoft.Identity.Service.Presentation.Razor.Enums;
using ZyunSoft.Identity.Service.Presentation.Razor.Mapping;
using ZyunSoft.Identity.Service.Presentation.Razor.Models;
using ZyunSoft.Identity.Service.Presentation.Razor.Services;
using ZyunSoft.Identity.Service.Presentation.Razor.Services.SignInMethod;

namespace ZyunSoft.Identity.Service.Presentation.Razor.Pages.Auth;

[AllowAnonymous]
public sealed class IndexModel(
	ProjectRepository projectRepository,
	AuthFlowRepository authFlowRepository,
	UserRepository userRepository,
	UserNicknameReservationService userNicknameReservationService,
	IClientIpAddressService clientIpAddressService,
	ICurrentLanguageContext currentLanguageContext,
	SignInMethodService signInMethodService,
	IOptions<AuthenticationEnvironmentOptions> authenticationEnvironmentOptions) : PageModel
{
	public AuthFlowState FlowType { get; private set; } = AuthFlowState.Authentication;
	public Guid? Uuid { get; private set; }
	public User? CurrentUser { get; private set; }
	public string? Nickname { get; private set; }
	public string? ConfirmationCode { get; private set; }
	public string? ErrorCode { get; private set; }
	public string? NicknameErrorMessage => GetNicknameErrorMessage(ErrorCode);
	public bool HasNicknameError => NicknameErrorMessage is not null;
	public string? ConfirmationErrorMessage => GetConfirmationErrorMessage(ErrorCode);
	public bool HasConfirmationError => ConfirmationErrorMessage is not null;
	public bool IsTwoFactorEnabled { get; private set; }
	public IReadOnlyList<SignInMethodViewModel> SignInMethods { get; private set; } = [];
	public Project? CurrentProject { get; private set; }
	public Language CurrentLanguage { get; } = currentLanguageContext.Current;

	public async Task<IActionResult> OnGetAsync(
		Guid? uuid = null,
		string? nickname = null,
		string? code = null,
		bool? twofa = null,
		string? error = null,
		CancellationToken cancellationToken = default)
	{
		LoadPageState(nickname, code, error, twofa);

		AuthFlow? authFlow = await ResolveAuthFlowAsync(uuid, cancellationToken);
		if (authFlow is null)
		{
			FlowType = AuthFlowState.Missing;
			Uuid = null;
			return Page();
		}

		return await ApplyAuthFlowAsync(authFlow, cancellationToken);
	}

	public async Task<IActionResult> OnPostStartRegistrationAsync(
		Guid? uuid,
		string nickname,
		CancellationToken cancellationToken = default)
	{
		LoadPageState(nickname, null, null, null);

		AuthFlow? authFlow = await ResolveAuthFlowAsync(uuid, cancellationToken);
		if (authFlow is null)
		{
			FlowType = AuthFlowState.Missing;
			Uuid = null;
			return Page();
		}

		try
		{
			Nickname nicknameValue = new(nickname);
			var nicknameTaken = await userNicknameReservationService.IsTakenAsync(nicknameValue, cancellationToken);
			if (nicknameTaken)
			{
				return ReturnNicknameErrorAsync(authFlow, nicknameValue.Value, AuthErrorCodes.NicknameTaken);
			}

			authFlow.PrepareRegistration(nicknameValue);
			_ = await authFlowRepository.SaveAsync(authFlow.Data, authFlow.Id, cancellationToken);

			TimeSpan timeToLive = authFlow.Data.ExpiresAt - DateTimeOffset.UtcNow;
			var reserved = await userNicknameReservationService.TryReserveAsync(
				nicknameValue,
				authFlow.Id.Value,
				timeToLive,
				cancellationToken);
			if (!reserved)
			{
				authFlow.PrepareAuthentication();
				_ = await authFlowRepository.SaveAsync(authFlow.Data, authFlow.Id, cancellationToken);
				return ReturnNicknameErrorAsync(authFlow, nicknameValue.Value, AuthErrorCodes.NicknameTaken);
			}

			await RenewAuthFlowLifecycleAsync(authFlow, cancellationToken);

			return Redirect($"/auth/{authFlow.Id.Value:D}");
		}
		catch (NicknameEmptyException)
		{
			return ReturnNicknameErrorAsync(authFlow, nickname, AuthErrorCodes.NicknameEmpty);
		}
		catch (NicknameTooShortException)
		{
			return ReturnNicknameErrorAsync(authFlow, nickname, AuthErrorCodes.NicknameTooShort);
		}
		catch (NicknameTooLongException)
		{
			return ReturnNicknameErrorAsync(authFlow, nickname, AuthErrorCodes.NicknameTooLong);
		}
		catch (NicknameInvalidCharactersException)
		{
			return ReturnNicknameErrorAsync(authFlow, nickname, AuthErrorCodes.NicknameInvalid);
		}
	}

	public async Task<IActionResult> OnPostCancelAsync(
		Guid? uuid,
		CancellationToken cancellationToken = default)
	{
		AuthFlow? authFlow = await ResolveAuthFlowAsync(uuid, cancellationToken);
		if (authFlow is null)
		{
			return Redirect("/auth");
		}

		if (authFlow.Data.Status == AuthFlowStatus.Pending)
		{
			Nickname? reservedNickname = authFlow.Data.Nickname;
			if (reservedNickname is not null)
			{
				_ = await userNicknameReservationService.ReleaseAsync(
					reservedNickname,
					authFlow.Id.Value,
					cancellationToken);
			}
		}

		authFlow.PrepareAuthentication();
		_ = await authFlowRepository.SaveAsync(authFlow.Data, authFlow.Id, cancellationToken);
		await RenewAuthFlowLifecycleAsync(authFlow, cancellationToken);

		return Redirect($"/auth/{authFlow.Id.Value:D}");
	}

	private async Task<PageResult> ApplyAuthFlowAsync(AuthFlow authFlow, CancellationToken cancellationToken)
	{
		ArgumentNullException.ThrowIfNull(authFlow);

		await RenewAuthFlowLifecycleAsync(authFlow, cancellationToken);

		if (authFlow.Data.Status == AuthFlowStatus.Succeeded)
		{
			await ApplySucceededAuthFlowAsync(authFlow, cancellationToken);
			return Page();
		}

		ApplyPendingAuthFlow(authFlow);

		return Page();
	}

	private void ApplyPendingAuthFlow(AuthFlow authFlow)
	{
		ArgumentNullException.ThrowIfNull(authFlow);

		Uuid = authFlow.Id.Value;
		FlowType = AuthFlowStateMapper.Map(authFlow);
		Nickname = authFlow.Data.Nickname?.Value ?? Nickname;
		CurrentUser = null;
		SignInMethods = signInMethodService.Build(CurrentProject!, authFlow, null);
	}

	private async Task ApplySucceededAuthFlowAsync(AuthFlow authFlow, CancellationToken cancellationToken)
	{
		ArgumentNullException.ThrowIfNull(authFlow);

		Uuid = authFlow.Id.Value;
		_ = CurrentProject
			?? throw new InvalidOperationException("Поточний проєкт не був ініціалізований через auth flow.");

		if (authFlow.Data.UserId is null)
		{
			ApplySuccessState(authFlow, null);
			FlowType = AuthFlowState.Confirm;
			_ = await authFlowRepository.SaveAsync(authFlow.Data, authFlow.Id, cancellationToken);
			return;
		}

		User user = await userRepository.GetByIdAsync(authFlow.Data.UserId, cancellationToken);
		ApplySuccessState(authFlow, user);

		if (await TrySwitchToLinkRequiredAsync(authFlow, user, cancellationToken))
		{
			return;
		}

		FlowType = AuthFlowState.Confirm;
		_ = await authFlowRepository.SaveAsync(authFlow.Data, authFlow.Id, cancellationToken);
	}

	private void ApplySuccessState(AuthFlow authFlow, User? user)
	{
		ArgumentNullException.ThrowIfNull(authFlow);

		CurrentUser = user;
		Nickname = authFlow.Data.Nickname?.Value ?? user?.Data.Nickname.Value ?? Nickname;
		SignInMethods = signInMethodService.Build(CurrentProject!, authFlow, user);
	}

	private async Task RenewAuthFlowLifecycleAsync(AuthFlow authFlow, CancellationToken cancellationToken)
	{
		ArgumentNullException.ThrowIfNull(authFlow);

		await authFlowRepository.RenewAsync(authFlow, cancellationToken);

		Nickname? reservedNickname = authFlow.Data.Nickname;
		if (reservedNickname is null)
		{
			return;
		}

		TimeSpan timeToLive = authFlow.Data.ExpiresAt - DateTimeOffset.UtcNow;
		if (timeToLive <= TimeSpan.Zero)
		{
			return;
		}

		_ = await userNicknameReservationService.RenewAsync(
			reservedNickname,
			authFlow.Id.Value,
			timeToLive,
			cancellationToken);
	}

	private void LoadPageState(
		string? nickname,
		string? code,
		string? error,
		bool? twofa)
	{
		Nickname = nickname;
		ConfirmationCode = code;
		ErrorCode = error;
		IsTwoFactorEnabled = twofa ?? false;
		SignInMethods = [];
		ViewData["Nickname"] = Nickname;
	}

	private async Task<AuthFlow?> ResolveAuthFlowAsync(Guid? uuid, CancellationToken cancellationToken)
	{
		return uuid.HasValue
			? await ResolveAuthFlowByIdAsync(uuid.Value, cancellationToken)
			: await GetOrCreateServiceAuthFlowAsync(cancellationToken);
	}

	private async Task<AuthFlow?> ResolveAuthFlowByIdAsync(Guid uuid, CancellationToken cancellationToken)
	{
		AuthFlow? authFlowById = await authFlowRepository.FindByIdAsync(
			new AuthFlowId(uuid),
			cancellationToken);
		if (authFlowById is null)
		{
			return null;
		}

		CurrentProject = await projectRepository.GetByIdAsync(authFlowById.Data.ProjectId, cancellationToken);
		Nickname = authFlowById.Data.Nickname?.Value;
		ViewData["Nickname"] = Nickname;

		return authFlowById;
	}

	private async Task<AuthFlow> GetOrCreateServiceAuthFlowAsync(CancellationToken cancellationToken)
	{
		IpAddress ipAddress = clientIpAddressService.GetCurrentIpAddress();
		Project serviceProject = await projectRepository.GetByExternalIdAsync(
			new ProjectExternalId(authenticationEnvironmentOptions.Value.ProjectExternalId),
			cancellationToken);
		CurrentProject = serviceProject;
		ProjectId projectId = serviceProject.Id;

		AuthFlow? existingAuthFlow = await authFlowRepository.FindByIpAndProjectIdAsync(
			ipAddress,
			projectId,
			cancellationToken);
		if (existingAuthFlow is not null)
		{
			return existingAuthFlow;
		}

		AuthFlow createdAuthFlow = AuthFlow.CreateAuthentication(projectId, ipAddress);
		_ = await authFlowRepository.SaveAsync(createdAuthFlow.Data, createdAuthFlow.Id, cancellationToken);
		return createdAuthFlow;
	}

	private async Task<bool> TrySwitchToLinkRequiredAsync(
		AuthFlow authFlow,
		User user,
		CancellationToken cancellationToken)
	{
		ProjectRequiredProviders requiredProviders = CurrentProject!.Data.RequiredProviders;
		Provider connectedProviders = user.Data.ToProviderMask();

		if (!requiredProviders.HasAnyMissing(connectedProviders))
		{
			return false;
		}

		ProviderIdentity providerIdentity = authFlow.Data.ProviderIdentity
			?? throw new InvalidOperationException("Провайдер для auth flow не був ініціалізований.");

		authFlow.PrepareAddProvider(user.Id, providerIdentity);
		FlowType = AuthFlowState.LinkRequired;
		_ = await authFlowRepository.SaveAsync(authFlow.Data, authFlow.Id, cancellationToken);
		return true;
	}

	private PageResult ReturnNicknameErrorAsync(
		AuthFlow authFlow,
		string nickname,
		string errorCode)
	{
		ArgumentNullException.ThrowIfNull(authFlow);

		SignInMethods = signInMethodService.Build(CurrentProject!, authFlow, null);
		FlowType = AuthFlowState.Authentication;
		Uuid = authFlow.Id.Value;
		Nickname = nickname;
		ErrorCode = errorCode;
		ViewData["Nickname"] = Nickname;

		return Page();
	}

	private static string? GetNicknameErrorMessage(string? errorCode)
	{
		return errorCode switch
		{
			AuthErrorCodes.NicknameTaken => "Цей nickname вже зайнятий. Спробуйте інший.",
			AuthErrorCodes.NicknameEmpty => "Nickname не може бути порожнім.",
			AuthErrorCodes.NicknameTooShort => "Nickname занадто короткий.",
			AuthErrorCodes.NicknameTooLong => "Nickname занадто довгий.",
			AuthErrorCodes.NicknameInvalid => "Nickname містить некоректні символи.",
			_ => null
		};
	}

	private static string? GetConfirmationErrorMessage(string? errorCode)
	{
		return errorCode switch
		{
			AuthErrorCodes.TwoFactorInvalid or AuthErrorCodes.LegacyTwoFactorInvalid
				=> "Невірний код підтвердження. Спробуйте ще раз.",
			_ => null
		};
	}
}

#pragma warning restore CS1591
