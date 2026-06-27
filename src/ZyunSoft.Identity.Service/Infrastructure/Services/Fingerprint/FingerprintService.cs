using System.Security.Cryptography;
using System.Text;

using ZyunSoft.Identity.Service.Application.Services;

namespace ZyunSoft.Identity.Service.Infrastructure.Services.Fingerprint;

/// <summary>
/// Сервіс створення фінгерпрінта з секрету.
/// </summary>
public sealed class FingerprintService : IFingerprintService
{
	/// <summary>
	/// Створює фінгерпрінт зі значення секрету.
	/// </summary>
	/// <param name="value">Секрет для створення фінгерпрінта.</param>
	/// <returns>Фінгерпрінт у форматі hex-рядка.</returns>
	public string Create(string value)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(value);

		var payload = Encoding.UTF8.GetBytes(value);
		var hash = SHA256.HashData(payload);

		return Convert.ToHexString(hash).ToLowerInvariant();
	}
}
