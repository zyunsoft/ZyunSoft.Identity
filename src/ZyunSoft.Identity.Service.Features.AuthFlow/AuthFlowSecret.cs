using System.Security.Cryptography;

namespace ZyunSoft.Identity.Service.Features.AuthFlow;

/// <summary>
/// Секрет auth flow.
/// </summary>
public sealed record AuthFlowSecret
{
	private const int SecretLengthBytes = 32;

	/// <summary>Створює секрет із заданим значенням.</summary>
	public AuthFlowSecret(string value)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(value);
		Value = value.Trim();
	}

	/// <summary>Значення секрету.</summary>
	public string Value { get; }

	/// <summary>Створює криптографічно випадковий секрет.</summary>
	public static AuthFlowSecret NewSecret()
	{
		return new AuthFlowSecret(Convert.ToHexString(RandomNumberGenerator.GetBytes(SecretLengthBytes)).ToLowerInvariant());
	}

	/// <summary>Перевіряє відповідність значення секрету.</summary>
	public bool Matches(string value)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(value);
		return string.Equals(Value, value.Trim(), StringComparison.Ordinal);
	}
}
