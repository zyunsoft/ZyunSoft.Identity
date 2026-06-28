namespace ZyunSoft.Identity.Service.Presentation.Razor.Constants;

/// <summary>
/// Коди помилок для auth nickname validation.
/// </summary>
internal static class AuthErrorCodes
{
	internal const string NicknameTaken = "nickname-taken";
	internal const string NicknameEmpty = "nickname-empty";
	internal const string NicknameTooShort = "nickname-too-short";
	internal const string NicknameTooLong = "nickname-too-long";
	internal const string NicknameInvalid = "nickname-invalid";
	internal const string TwoFactorInvalid = "twofa-invalid";
	internal const string LegacyTwoFactorInvalid = "2fa-invalid";
}
