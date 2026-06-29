using System.Security.Cryptography;
using System.Text;

using ZyunSoft.Identity.Service.Application.Services;

namespace ZyunSoft.Identity.Service.Infrastructure.Services.SecretHash;

/// <summary>
/// Сервіс створення хешу секрету.
/// </summary>
public sealed class SecretHashService : ISecretHashService
{
	/// <summary>
	/// Створює хеш секрету зі значення секрету.
	/// </summary>
	/// <param name="value">Секрет для створення хешу.</param>
	/// <returns>Хеш у форматі hex-рядка.</returns>
	public string Create(string value)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(value);

		var payload = Encoding.UTF8.GetBytes(value);
		var hash = SHA256.HashData(payload);

		return Convert.ToHexString(hash).ToLowerInvariant();
	}
}
