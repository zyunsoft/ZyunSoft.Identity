#pragma warning disable CS1591

using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ZyunSoft.Identity.Service.Presentation.Http.Razor.Pages.Auth;

public sealed class IndexModel : PageModel
{
	private const string AuthenticationType = "authentication";
	private const string RegistrationType = "registration";
	private const string RegistrationProviderType = "registration-provider";
	private const string LinkRequiredType = "link-required";

	public string FlowType { get; private set; } = AuthenticationType;
	public string? Nickname { get; private set; }
	public string? ErrorCode { get; private set; }
	public IReadOnlyList<SignInMethodViewModel> SignInMethods { get; private set; } = [];

	public bool IsAuthentication => FlowType == AuthenticationType;
	public bool IsRegistration => FlowType == RegistrationType;
	public bool IsRegistrationProvider => FlowType == RegistrationProviderType;
	public bool IsLinkRequired => FlowType == LinkRequiredType;
	public bool HasNicknameTakenError => ErrorCode == "nickname-taken";

	public void OnGet(string? type = null, string? nickname = null, string? error = null)
	{
		if (string.IsNullOrWhiteSpace(type))
		{
			Nickname = NormalizeNickname(nickname);
			ErrorCode = NormalizeErrorCode(error);
			SignInMethods = BuildSignInMethods();
			return;
		}

		var normalizedType = type.Trim().ToLowerInvariant();
		if (normalizedType is AuthenticationType or RegistrationType or RegistrationProviderType or LinkRequiredType)
		{
			FlowType = normalizedType;
		}

		Nickname = NormalizeNickname(nickname);
		ErrorCode = NormalizeErrorCode(error);
		SignInMethods = BuildSignInMethods();
	}

	private static string? NormalizeNickname(string? nickname)
	{
		if (string.IsNullOrWhiteSpace(nickname))
		{
			return null;
		}

		return nickname.Trim();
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
