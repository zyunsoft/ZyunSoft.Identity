#pragma warning disable CS1591

using System.Security.Claims;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

using ZyunSoft.Identity.Service.Presentation.Razor.Constants;

namespace ZyunSoft.Identity.Service.Presentation.Razor.Pages.Auth;

[AllowAnonymous]
public sealed class IndexModel : PageModel
{
	private const string DefaultProjectName = "Zyun ID";
	private const string DefaultProjectDescription = "Вхід, реєстрація та підключення способів входу.";
	private const string AuthenticationType = "authentication";
	private const string ConfirmType = "confirm";
	private const string ConfirmedType = "confirmed";
	private const string CancelledType = "cancelled";
	private const string RegistrationType = "registration";
	private const string RegistrationProviderType = "registration-provider";
	private const string LinkRequiredType = "link-required";

	public string FlowType { get; private set; } = AuthenticationType;
	public Guid? Uuid { get; private set; }
	public string? Nickname { get; private set; }
	public string? ConfirmationCode { get; private set; }
	public string? ErrorCode { get; private set; }
	public bool IsTwoFactorEnabled { get; private set; }
	public IReadOnlyList<SignInMethodViewModel> SignInMethods { get; private set; } = [];
	public string ProjectName => User.FindFirstValue(AuthenticationClaimTypes.ProjectName) ?? DefaultProjectName;
	public string ProjectDescription => User.FindFirstValue(AuthenticationClaimTypes.ProjectDescription) ?? DefaultProjectDescription;

	public bool IsAuthentication => FlowType == AuthenticationType;
	public bool IsConfirm => FlowType == ConfirmType;
	public bool IsConfirmed => FlowType == ConfirmedType;
	public bool IsCancelled => FlowType == CancelledType;
	public bool IsRegistration => FlowType == RegistrationType;
	public bool IsRegistrationProvider => FlowType == RegistrationProviderType;
	public bool IsLinkRequired => FlowType == LinkRequiredType;
	public bool HasNicknameTakenError => ErrorCode == "nickname-taken";
	public bool HasTwoFactorInvalidError => ErrorCode is "twofa-invalid" or "2fa-invalid";

	public Task<IActionResult> OnGetAsync(
		Guid? uuid = null,
		string? type = null,
		string? nickname = null,
		string? code = null,
		bool? twofa = null,
		string? error = null)
	{
		Uuid = uuid;

		if (string.IsNullOrWhiteSpace(type))
		{
			Nickname = NormalizeNickname(nickname);
			ConfirmationCode = NormalizeCode(code);
			IsTwoFactorEnabled = twofa ?? false;
			ErrorCode = NormalizeErrorCode(error);
			SignInMethods = BuildSignInMethods();
			return Task.FromResult<IActionResult>(Page());
		}

		var normalizedType = type.Trim().ToLowerInvariant();
		if (normalizedType is AuthenticationType or ConfirmType or ConfirmedType or CancelledType or RegistrationType or RegistrationProviderType or LinkRequiredType)
		{
			FlowType = normalizedType;
		}

		Nickname = NormalizeNickname(nickname);
		ConfirmationCode = NormalizeCode(code);
		IsTwoFactorEnabled = twofa ?? false;
		ErrorCode = NormalizeErrorCode(error);
		SignInMethods = BuildSignInMethods();

		return Task.FromResult<IActionResult>(Page());
	}

	private static string? NormalizeNickname(string? nickname)
	{
		if (string.IsNullOrWhiteSpace(nickname))
		{
			return null;
		}

		return nickname.Trim();
	}

	private static string? NormalizeCode(string? code)
	{
		if (string.IsNullOrWhiteSpace(code))
		{
			return null;
		}

		return code.Trim();
	}

	private static string? NormalizeErrorCode(string? errorCode)
	{
		if (string.IsNullOrWhiteSpace(errorCode))
		{
			return null;
		}

		return errorCode.Trim().ToLowerInvariant();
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
