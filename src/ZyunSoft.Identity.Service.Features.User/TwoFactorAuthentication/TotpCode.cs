using ZyunSoft.Identity.Service.Features.User.TwoFactorAuthentication.Exceptions;

namespace ZyunSoft.Identity.Service.Features.User.TwoFactorAuthentication;

/// <summary>
/// Одноразовий шестизначний код TOTP.
/// </summary>
public sealed record TotpCode
{
	/// <summary>
	/// Нормалізований код.
	/// </summary>
	public string Value { get; }

	/// <summary>
	/// Створює код TOTP.
	/// </summary>
	/// <param name="value">Введене значення коду.</param>
	/// <exception cref="TotpCodeInvalidException">Виникає, коли формат коду некоректний.</exception>
	public TotpCode(string value)
	{
		var normalized = value?.Trim() ?? string.Empty;
		if (normalized.Length != 6 || normalized.Any(static character => character is < '0' or > '9'))
		{
			throw new TotpCodeInvalidException();
		}

		Value = normalized;
	}
}
