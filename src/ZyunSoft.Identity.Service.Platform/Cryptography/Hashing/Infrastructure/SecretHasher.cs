using System.Security.Cryptography;
using System.Text;

namespace ZyunSoft.Identity.Service.Platform.Cryptography.Hashing.Infrastructure;

/// <summary>
/// Сервіс створення хешу секрету.
/// </summary>
public sealed class SecretHasher : ISecretHasher
{
	/// <summary>
	/// Створює хеш секрету зі значення секрету.
	/// </summary>
	/// <param name="value">Секрет для створення хешу.</param>
	/// <returns>Хеш у форматі hex-рядка.</returns>
	public string Hash(string value)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(value);

		var payload = Encoding.UTF8.GetBytes(value);
		var hash = SHA256.HashData(payload);

		return Convert.ToHexString(hash).ToLowerInvariant();
	}
}
