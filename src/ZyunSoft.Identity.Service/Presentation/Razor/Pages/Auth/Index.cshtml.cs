#pragma warning disable CS1591

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;

using ZyunSoft.Identity.Service.Application.Context;
using ZyunSoft.Identity.Service.Application.Features.User.Services;
using ZyunSoft.Identity.Service.Domain.AuthFlow;
using ZyunSoft.Identity.Service.Domain.Project;
using ZyunSoft.Identity.Service.Domain.Shared.Enums;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.AuthFlowId;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.IpAddress;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.Nickname;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.Nickname.Exceptions;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.ProjectExternalId;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.ProjectId;
using ZyunSoft.Identity.Service.Infrastructure.Configuration.Authentication;
using ZyunSoft.Identity.Service.Presentation.Razor.Constants;
using ZyunSoft.Identity.Service.Presentation.Razor.Enums;
using ZyunSoft.Identity.Service.Presentation.Razor.Mapping;
using ZyunSoft.Identity.Service.Presentation.Razor.Models;
using ZyunSoft.Identity.Service.Presentation.Razor.Services;

namespace ZyunSoft.Identity.Service.Presentation.Razor.Pages.Auth;

[AllowAnonymous]
public sealed class IndexModel(
	ProjectRepository projectRepository,
	AuthFlowRepository authFlowRepository,
	UserNicknameReservationService userNicknameReservationService,
	IClientIpAddressService clientIpAddressService,
	ICurrentLanguageContext currentLanguageContext,
	IOptions<AuthenticationEnvironmentOptions> authenticationEnvironmentOptions) : PageModel
{
	public AuthFlowState FlowType { get; private set; } = AuthFlowState.Authentication;
	public Guid? Uuid { get; private set; }
	public string? Nickname { get; private set; }
	public string? ConfirmationCode { get; private set; }
	public string? ErrorCode { get; private set; }
	public bool IsTwoFactorEnabled { get; private set; }
	public IReadOnlyList<SignInMethodViewModel> SignInMethods { get; private set; } = [];
	public Project? CurrentProject { get; private set; }
	public Language CurrentLanguage { get; private set; }

	public async Task<IActionResult> OnGetAsync(
		Guid? uuid = null,
		string? nickname = null,
		string? code = null,
		bool? twofa = null,
		string? error = null,
		CancellationToken cancellationToken = default)
	{
		await LoadPageStateAsync(nickname, code, error, twofa, cancellationToken);

		if (uuid.HasValue)
		{
			AuthFlow? authFlow = await authFlowRepository.FindByIdAsync(
				new AuthFlowId(uuid.Value),
				cancellationToken);

			if (authFlow is null)
			{
				FlowType = AuthFlowState.Missing;
				Uuid = null;
				return Page();
			}

			CurrentProject = await projectRepository.GetByIdAsync(
				authFlow.Data.ProjectId,
				cancellationToken);
			CurrentLanguage = currentLanguageContext.Current;

			return await ApplyAuthFlowAsync(authFlow, cancellationToken);
		}

		IpAddress ipAddress = clientIpAddressService.GetCurrentIpAddress();
		Project currentProject = CurrentProject
			?? throw new InvalidOperationException("Поточний проєкт не був ініціалізований.");
		ProjectId projectId = currentProject.Id;

		AuthFlow? existingAuthFlow = await authFlowRepository.FindByIpAndProjectIdAsync(
			ipAddress,
			projectId,
			cancellationToken);

		if (existingAuthFlow is null)
		{
			existingAuthFlow = AuthFlow.CreateAuthentication(projectId, ipAddress);
			_ = await authFlowRepository.SaveAsync(existingAuthFlow.Data, existingAuthFlow.Id, cancellationToken);
		}

		return await ApplyAuthFlowAsync(existingAuthFlow, cancellationToken);
	}

	public async Task<IActionResult> OnPostStartRegistrationAsync(
		Guid? uuid,
		string nickname,
		CancellationToken cancellationToken = default)
	{
		await LoadPageStateAsync(nickname, null, null, null, cancellationToken);

		AuthFlow? authFlow = await ResolveAuthFlowForRegistrationAsync(uuid, cancellationToken);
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
				return await ReturnNicknameErrorAsync(authFlow, nicknameValue.Value, AuthErrorCodes.NicknameTaken, cancellationToken);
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
				return await ReturnNicknameErrorAsync(authFlow, nicknameValue.Value, AuthErrorCodes.NicknameTaken, cancellationToken);
			}

			await RenewAuthFlowLifecycleAsync(authFlow, cancellationToken);

			return Redirect($"/auth/{authFlow.Id.Value:D}");
		}
		catch (NicknameEmptyException)
		{
			return await ReturnNicknameErrorAsync(authFlow, nickname, AuthErrorCodes.NicknameEmpty, cancellationToken);
		}
		catch (NicknameTooShortException)
		{
			return await ReturnNicknameErrorAsync(authFlow, nickname, AuthErrorCodes.NicknameTooShort, cancellationToken);
		}
		catch (NicknameTooLongException)
		{
			return await ReturnNicknameErrorAsync(authFlow, nickname, AuthErrorCodes.NicknameTooLong, cancellationToken);
		}
		catch (NicknameInvalidCharactersException)
		{
			return await ReturnNicknameErrorAsync(authFlow, nickname, AuthErrorCodes.NicknameInvalid, cancellationToken);
		}
	}

	public async Task<IActionResult> OnPostCancelRegistrationAsync(
		Guid? uuid,
		CancellationToken cancellationToken = default)
	{
		AuthFlow? authFlow = await ResolveAuthFlowForRegistrationAsync(uuid, cancellationToken);
		if (authFlow is null)
		{
			return Redirect("/auth");
		}

		Nickname? reservedNickname = authFlow.Data.Nickname;
		if (reservedNickname is not null)
		{
			_ = await userNicknameReservationService.ReleaseAsync(
				reservedNickname,
				authFlow.Id.Value,
				cancellationToken);
		}

		authFlow.PrepareAuthentication();
		_ = await authFlowRepository.SaveAsync(authFlow.Data, authFlow.Id, cancellationToken);
		await RenewAuthFlowLifecycleAsync(authFlow, cancellationToken);

		return Redirect("/auth");
	}

	private async Task<PageResult> ApplyAuthFlowAsync(AuthFlow authFlow, CancellationToken cancellationToken)
	{
		ArgumentNullException.ThrowIfNull(authFlow);

		await RenewAuthFlowLifecycleAsync(authFlow, cancellationToken);

		return ApplyAuthFlow(authFlow);
	}

	private PageResult ApplyAuthFlow(AuthFlow authFlow)
	{
		ArgumentNullException.ThrowIfNull(authFlow);

		Uuid = authFlow.Id.Value;
		FlowType = AuthFlowStateMapper.Map(authFlow);
		Nickname = authFlow.Data.Nickname?.Value ?? Nickname;

		return Page();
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

	private async Task LoadPageStateAsync(
		string? nickname,
		string? code,
		string? error,
		bool? twofa,
		CancellationToken cancellationToken)
	{
		Guid serviceProjectExternalId = authenticationEnvironmentOptions.Value.ProjectExternalId;
		ProjectExternalId projectExternalId = new(serviceProjectExternalId);
		Project fallbackProject = await projectRepository.GetByExternalIdAsync(projectExternalId, cancellationToken);

		CurrentProject = fallbackProject;
		CurrentLanguage = currentLanguageContext.Current;
		Nickname = nickname;
		ConfirmationCode = code;
		ErrorCode = error?.Trim();
		IsTwoFactorEnabled = twofa ?? false;
		SignInMethods = BuildSignInMethods();
		ViewData["Nickname"] = Nickname;
	}

	private async Task<AuthFlow?> ResolveAuthFlowForRegistrationAsync(Guid? uuid, CancellationToken cancellationToken)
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
			CurrentLanguage = currentLanguageContext.Current;
			Nickname = authFlowById.Data.Nickname?.Value;
			ViewData["Nickname"] = Nickname;

			return authFlowById;
		}

		IpAddress ipAddress = clientIpAddressService.GetCurrentIpAddress();
		ProjectId projectId;
		if (CurrentProject is not null)
		{
			projectId = CurrentProject.Id;
		}
		else
		{
			Guid serviceProjectExternalId = authenticationEnvironmentOptions.Value.ProjectExternalId;
			ProjectExternalId projectExternalId = new(serviceProjectExternalId);
			Project serviceProject = await projectRepository.GetByExternalIdAsync(projectExternalId, cancellationToken);
			projectId = serviceProject.Id;
		}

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

	private async Task<IActionResult> ReturnNicknameErrorAsync(
		AuthFlow authFlow,
		string nickname,
		string errorCode,
		CancellationToken cancellationToken)
	{
		ArgumentNullException.ThrowIfNull(authFlow);

		_ = cancellationToken;

		if (CurrentProject is null)
		{
			Guid serviceProjectExternalId = authenticationEnvironmentOptions.Value.ProjectExternalId;
			ProjectExternalId projectExternalId = new(serviceProjectExternalId);
			CurrentProject = await projectRepository.GetByExternalIdAsync(projectExternalId, cancellationToken);
		}

		CurrentLanguage = currentLanguageContext.Current;
		SignInMethods = BuildSignInMethods();
		FlowType = AuthFlowState.Authentication;
		Uuid = authFlow.Id.Value;
		Nickname = nickname;
		ErrorCode = errorCode;
		ViewData["Nickname"] = Nickname;

		return Page();
	}

	private static IReadOnlyList<SignInMethodViewModel> BuildSignInMethods()
	{
		return
		[
			new SignInMethodViewModel
			{
				Name = "Discord",
				Icon = "fa-brands:discord",
				Description = "Вхід через Discord.",
				IsRequired = true,
				IsConnected = true
			},
			new SignInMethodViewModel
			{
				Name = "Telegram",
				Icon = "mdi:telegram",
				Description = "Вхід через Telegram.",
				IsRequired = true,
				IsConnected = false
			},
			new SignInMethodViewModel
			{
				Name = "Google",
				Icon = "logos:google-icon",
				Description = "Додатковий спосіб входу.",
				IsRequired = false,
				IsConnected = true
			}
		];
	}
}

#pragma warning restore CS1591
