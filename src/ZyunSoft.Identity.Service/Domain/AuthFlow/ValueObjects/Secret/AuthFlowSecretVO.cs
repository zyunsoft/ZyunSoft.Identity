using System.Security.Cryptography;

namespace ZyunSoft.Identity.Service.Domain.AuthFlow.ValueObjects.Secret;

/// <summary>
/// Секрет auth flow.
/// </summary>
public sealed record AuthFlowSecretVO
{
	private const int SecretLengthBytes = 32;

	/// <summary>
	/// Значення секрету.
	/// </summary>
	public string Value { get; }

	/// <summary>
	/// Створює секрет auth flow.
	/// </summary>
	/// <param name="value">Рядкове значення секрету.</param>
	public AuthFlowSecretVO(string value)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(value);

		Value = value.Trim();
	}

	/// <summary>
	/// Створює новий секрет auth flow.
	/// </summary>
	/// <returns>Новий секрет auth flow.</returns>
	public static AuthFlowSecretVO NewSecret()
	{
		var bytes = RandomNumberGenerator.GetBytes(SecretLengthBytes);
		return new AuthFlowSecretVO(Convert.ToHexString(bytes).ToLowerInvariant());
	}

	/// <summary>
	/// Перевіряє збіг секрету.
	/// </summary>
	/// <param name="secret">Секрет для порівняння.</param>
	/// <returns>True, якщо секрет збігається.</returns>
	public bool Matches(string secret)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(secret);

		return string.Equals(Value, secret.Trim(), StringComparison.Ordinal);
	}

	/// <summary>
	/// Повертає рядкове представлення секрету.
	/// </summary>
	/// <returns>Рядкове представлення секрету.</returns>
	public override string ToString()
	{
		return Value;
	}
}
