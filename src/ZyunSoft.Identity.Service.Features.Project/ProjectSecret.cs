using System.Security.Cryptography;

namespace ZyunSoft.Identity.Service.Features.Project;

/// <summary>
/// Секрет проєкта, який передається інтегрованому застосунку лише під час створення або ротації.
/// </summary>
public sealed record ProjectSecret
{
	private const int LengthBytes = 32;

	/// <summary>
	/// Створює секрет із заданого значення.
	/// </summary>
	/// <param name="value">Значення секрету.</param>
	public ProjectSecret(string value)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(value);
		Value = value.Trim();
	}

	/// <summary>
	/// Значення секрету.
	/// </summary>
	public string Value { get; }

	/// <summary>
	/// Створює криптографічно випадковий секрет проєкта.
	/// </summary>
	/// <returns>Новий секрет.</returns>
	public static ProjectSecret NewSecret()
	{
		return new ProjectSecret(Convert.ToHexString(RandomNumberGenerator.GetBytes(LengthBytes)).ToLowerInvariant());
	}
}
