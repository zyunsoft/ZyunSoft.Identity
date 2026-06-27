#pragma warning disable CS1591

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

using ZyunSoft.Identity.ApiClient.Contracts.Features.AuthFlow.Upsert;
using ZyunSoft.Identity.Service.Application.Features.Auth.Page;
using ZyunSoft.Identity.Service.Application.Features.AuthFlow.UpdateStatus;
using ZyunSoft.Identity.Service.Application.Features.AuthFlow.Upsert;
using ZyunSoft.Identity.Service.Application.Features.Project.ByExternalId;
using ZyunSoft.Identity.Service.Application.Services;
using ZyunSoft.Identity.Service.Contracts.Features.Auth.Page;
using ZyunSoft.Identity.Service.Contracts.Features.AuthFlow.UpdateStatus;
using ZyunSoft.Identity.Service.Contracts.Features.Project.ByExternalId;
using ZyunSoft.Identity.Service.Domain.AuthFlow.Enums;
using ZyunSoft.Identity.Service.Domain.AuthFlow.Exceptions;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.Nickname.Exceptions;
using ZyunSoft.Identity.Service.Presentation.Razor.Constants;

namespace ZyunSoft.Identity.Service.Presentation.Razor.Pages.Auth;

[AllowAnonymous]
public sealed class IndexModel(
	ResolveAuthPageContextUseCase resolveAuthPageContextUseCase,
	AuthFlowUpsertUseCase authFlowUpsertUseCase,
	UpdateAuthFlowStatusUseCase updateAuthFlowStatusUseCase,
	GetProjectByExternalIdUseCase getProjectByExternalIdUseCase,
	IClientIpAddressAccessor clientIpAddressAccessor,
	IConfiguration configuration) : PageModel
{
	private const string DefaultProjectName = "Zyun ID";
	private const string DefaultProjectDescription = "Вхід, реєстрація та підключення способів входу.";
	private const string AuthenticationType = "authentication";
	private const string ConfirmType = "confirm";
	private const string ConfirmedType = "confirmed";
	private const string CancelledType = "cancelled";
	private const string RegistrationType = "registration";
	private const string LinkRequiredType = "link-required";
	private const string MissingType = "missing";

	public string FlowType { get; private set; } = AuthenticationType;
	public Guid? Uuid { get; private set; }
	public string? Nickname { get; private set; }
	public string? ConfirmationCode { get; private set; }
	public string? ErrorCode { get; private set; }
	public bool IsTwoFactorEnabled { get; private set; }
	public IReadOnlyList<SignInMethodViewModel> SignInMethods { get; private set; } = [];
	public string ProjectName { get; private set; } = DefaultProjectName;
	public string ProjectDescription { get; private set; } = DefaultProjectDescription;
	public bool ShouldExposeAuthFlowId { get; private set; } = true;

	public bool IsAuthentication => FlowType == AuthenticationType;
	public bool IsConfirm => FlowType == ConfirmType;
	public bool IsConfirmed => FlowType == ConfirmedType;
	public bool IsCancelled => FlowType == CancelledType;
	public bool IsRegistration => FlowType == RegistrationType;
	public bool IsLinkRequired => FlowType == LinkRequiredType;
	public bool IsFlowMissing => FlowType == MissingType;
	public bool HasNicknameTakenError => ErrorCode == "nickname-taken";
	public bool HasNicknameEmptyError => ErrorCode == "nickname-empty";
	public bool HasNicknameTooShortError => ErrorCode == "nickname-too-short";
	public bool HasNicknameTooLongError => ErrorCode == "nickname-too-long";
	public bool HasNicknameInvalidError => ErrorCode == "nickname-invalid";
	public bool HasTwoFactorInvalidError => ErrorCode is "twofa-invalid" or "2fa-invalid";

	public async Task<IActionResult> OnGetAsync(
		Guid? uuid = null,
		string? nickname = null,
		string? code = null,
		bool? twofa = null,
		string? error = null,
		CancellationToken cancellationToken = default)
	{
		Uuid = uuid;

		ResolveAuthPageContextInput contextInput = new(
			uuid,
			GetRequiredProjectExternalId(),
			clientIpAddressAccessor.GetCurrentIpAddress(),
			true);

		ResolveAuthPageContextResult contextResult = await resolveAuthPageContextUseCase.ExecuteAsync(
			contextInput,
			cancellationToken);

		ShouldExposeAuthFlowId = CanExposeAuthFlowId(contextResult.Project.ExternalId);
		Uuid = contextResult.AuthFlowId ?? uuid;
		ProjectName = contextResult.Project.Name;
		ProjectDescription = contextResult.Project.Description;
		Nickname = contextResult.Nickname ?? NormalizeText(nickname);
		ViewData["Nickname"] = Nickname;

		FlowType = ResolveFlowType(contextResult);

		if (!ShouldExposeAuthFlowId && uuid.HasValue)
		{
			return RedirectToPage("/auth/index", new { nickname, code, twofa, error });
		}

		ConfirmationCode = NormalizeText(code);
		IsTwoFactorEnabled = twofa ?? false;
		ErrorCode = NormalizeErrorCode(error);
		SignInMethods = BuildSignInMethods();

		return Page();
	}

	public async Task<IActionResult> OnPostConfirmAsync(Guid uuid, CancellationToken cancellationToken = default)
	{
		UpdateAuthFlowStatusResult result = await updateAuthFlowStatusUseCase.ExecuteAsync(
			new UpdateAuthFlowStatusInput(uuid, AuthFlowStatus.Succeeded),
			cancellationToken);

		return await RedirectToAuthPageAsync(result.AuthFlowId, cancellationToken);
	}

	public async Task<IActionResult> OnPostCancelAsync(Guid uuid, CancellationToken cancellationToken = default)
	{
		UpdateAuthFlowStatusResult result = await updateAuthFlowStatusUseCase.ExecuteAsync(
			new UpdateAuthFlowStatusInput(uuid, AuthFlowStatus.Cancelled),
			cancellationToken);

		return await RedirectToAuthPageAsync(result.AuthFlowId, cancellationToken);
	}

	public async Task<IActionResult> OnPostStartRegistrationAsync(
		string nickname,
		CancellationToken cancellationToken = default)
	{
		try
		{
			GetProjectByExternalIdResult projectResult = await getProjectByExternalIdUseCase.ExecuteAsync(
				new GetProjectByExternalIdInput(GetRequiredProjectExternalId()),
				cancellationToken);

			var currentIpAddress = clientIpAddressAccessor.GetCurrentIpAddress();

			AuthFlowUpsertResult result = await authFlowUpsertUseCase.ExecuteAsync(
				new AuthFlowUpsertRegistrationInput(
					projectResult.Project.Id,
					currentIpAddress ?? string.Empty,
					nickname),
				cancellationToken);

			return RedirectToAuthPage(projectResult.Project.ExternalId, result.AuthFlowId);
		}
		catch (AuthFlowRegistrationNicknameUnavailableException)
		{
			return RedirectToAuthPage(null, null, new
			{
				nickname,
				error = "nickname-taken"
			});
		}
		catch (NicknameEmptyException)
		{
			return RedirectToAuthPage(null, null, new
			{
				nickname,
				error = "nickname-empty"
			});
		}
		catch (NicknameTooShortException)
		{
			return RedirectToAuthPage(null, null, new
			{
				nickname,
				error = "nickname-too-short"
			});
		}
		catch (NicknameTooLongException)
		{
			return RedirectToAuthPage(null, null, new
			{
				nickname,
				error = "nickname-too-long"
			});
		}
		catch (NicknameInvalidCharactersException)
		{
			return RedirectToAuthPage(null, null, new
			{
				nickname,
				error = "nickname-invalid"
			});
		}
	}

	public async Task<IActionResult> OnPostStartAuthenticationAsync(CancellationToken cancellationToken = default)
	{
		GetProjectByExternalIdResult projectResult = await getProjectByExternalIdUseCase.ExecuteAsync(
			new GetProjectByExternalIdInput(GetRequiredProjectExternalId()),
			cancellationToken);

		var currentIpAddress = clientIpAddressAccessor.GetCurrentIpAddress();

		AuthFlowUpsertResult result = await authFlowUpsertUseCase.ExecuteAsync(
			new AuthFlowUpsertAuthenticationInput(
				projectResult.Project.Id,
				currentIpAddress ?? string.Empty),
			cancellationToken);

		return RedirectToAuthPage(projectResult.Project.ExternalId, result.AuthFlowId);
	}

	private Guid GetRequiredProjectExternalId()
	{
		var value = configuration[AuthenticationEnvironmentVariableNames.ProjectExternalId];
		if (!Guid.TryParse(value, out Guid projectExternalId))
		{
			throw new InvalidOperationException(
				$"Змінна середовища '{AuthenticationEnvironmentVariableNames.ProjectExternalId}' має містити коректний GUID.");
		}

		return projectExternalId;
	}

	private bool CanExposeAuthFlowId(Guid projectExternalId)
	{
		return projectExternalId != GetRequiredProjectExternalId();
	}

	private RedirectToPageResult RedirectToAuthPage(Guid? projectExternalId, Guid? authFlowId, object? routeValues = null)
	{
		if (authFlowId is not null && projectExternalId.HasValue && CanExposeAuthFlowId(projectExternalId.Value))
		{
			return RedirectToPage("/auth/index", new { uuid = authFlowId.Value });
		}

		return routeValues is null
			? RedirectToPage("/auth/index")
			: RedirectToPage("/auth/index", routeValues);
	}

	private async Task<IActionResult> RedirectToAuthPageAsync(Guid authFlowId, CancellationToken cancellationToken)
	{
		ResolveAuthPageContextResult contextResult = await resolveAuthPageContextUseCase.ExecuteAsync(
			new ResolveAuthPageContextInput(
				authFlowId,
				GetRequiredProjectExternalId(),
				clientIpAddressAccessor.GetCurrentIpAddress(),
				false),
			cancellationToken);

		return contextResult.Project.ExternalId == GetRequiredProjectExternalId()
			? RedirectToPage("/auth/index")
			: RedirectToPage("/auth/index", new { uuid = authFlowId });
	}

	private static string ResolveFlowType(ResolveAuthPageContextResult contextResult)
	{
		ArgumentNullException.ThrowIfNull(contextResult);

		if (contextResult.IsAuthFlowMissing)
		{
			return MissingType;
		}

		if (contextResult.AuthFlowStatus is AuthFlowStatus.Succeeded)
		{
			return ConfirmedType;
		}

		if (contextResult.AuthFlowStatus is AuthFlowStatus.Cancelled or AuthFlowStatus.Failed or AuthFlowStatus.Expired)
		{
			return CancelledType;
		}

		if (contextResult.AuthFlowStatus is AuthFlowStatus.Pending)
		{
			return contextResult.AuthFlowType is null
				? AuthenticationType
				: ToPendingFlowTypeName(contextResult.AuthFlowType.Value);
		}

		if (contextResult.AuthFlowType is not null)
		{
			return ToPendingFlowTypeName(contextResult.AuthFlowType.Value);
		}

		return AuthenticationType;
	}

	private static string ToPendingFlowTypeName(AuthFlowType flowType)
	{
		return flowType switch
		{
			AuthFlowType.Authentication => AuthenticationType,
			AuthFlowType.Registration => RegistrationType,
			AuthFlowType.AddProvider => LinkRequiredType,
			_ => AuthenticationType
		};
	}

	private static string? NormalizeText(string? value)
	{
		if (string.IsNullOrWhiteSpace(value))
		{
			return null;
		}

		return value.Trim();
	}

	private static string? NormalizeErrorCode(string? errorCode)
	{
		var normalizedValue = NormalizeText(errorCode);
		if (normalizedValue is null)
		{
			return null;
		}

		return normalizedValue.ToLowerInvariant();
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

public sealed class SignInMethodViewModel
{
	public required string Name { get; init; }

	public required string Icon { get; init; }

	public required string Description { get; init; }

	public bool IsRequired { get; init; }

	public bool IsConnected { get; init; }
}

#pragma warning restore CS1591
