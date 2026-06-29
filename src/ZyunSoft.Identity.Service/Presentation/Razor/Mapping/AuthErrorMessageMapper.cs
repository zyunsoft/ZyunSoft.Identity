using ZyunSoft.Identity.Service.Presentation.Razor.Constants;

namespace ZyunSoft.Identity.Service.Presentation.Razor.Mapping;

/// <summary>
/// Мапить коди помилок auth у текст для UI.
/// </summary>
internal static class AuthErrorMessageMapper
{
	/// <summary>
	/// Мапить код помилки nickname у текст.
	/// </summary>
	internal static string? MapNickname(string? errorCode)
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

	/// <summary>
	/// Мапить код помилки підтвердження у текст.
	/// </summary>
	internal static string? MapConfirmation(string? errorCode)
	{
		return errorCode switch
		{
			AuthErrorCodes.TwoFactorInvalid or AuthErrorCodes.LegacyTwoFactorInvalid
				=> "Невірний код підтвердження. Спробуйте ще раз.",
			_ => null
		};
	}
}
