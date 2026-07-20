using System.Security.Cryptography;
using System.Text;

namespace ZyunSoft.Identity.ApiClient.Contracts.AuthFlow;

/// <summary>Створює та перевіряє підпис webhook доставки auth flow.</summary>
public static class AuthFlowDeliveryWebhookSignature
{
	private const string Prefix = "sha256=";

	/// <summary>Створює значення заголовка <c>X-Zyun-Signature</c>.</summary>
	/// <param name="projectSecret">Незахешований секрет проєкта.</param>
	/// <param name="body">Незмінені байти HTTP-тіла.</param>
	/// <returns>Значення підпису у форматі <c>sha256=&lt;hex&gt;</c>.</returns>
	public static string Create(string projectSecret, ReadOnlySpan<byte> body)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(projectSecret);

		var secretBytes = Encoding.UTF8.GetBytes(projectSecret);
		var secretHash = SHA256.HashData(secretBytes);
		var secretHashText = Convert.ToHexStringLower(secretHash);
		return CreateFromSecretHash(secretHashText, body);
	}

	/// <summary>Створює підпис із SHA-256 хешу секрету проєкта.</summary>
	/// <param name="projectSecretHash">Нормалізований SHA-256 хеш секрету проєкта.</param>
	/// <param name="body">Незмінені байти HTTP-тіла.</param>
	/// <returns>Значення підпису у форматі <c>sha256=&lt;hex&gt;</c>.</returns>
	public static string CreateFromSecretHash(string projectSecretHash, ReadOnlySpan<byte> body)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(projectSecretHash);

		var key = Encoding.UTF8.GetBytes(projectSecretHash);
		var signature = HMACSHA256.HashData(key, body);
		return $"{Prefix}{Convert.ToHexStringLower(signature)}";
	}

	/// <summary>Перевіряє значення заголовка підпису в сталому часі.</summary>
	/// <param name="signature">Значення заголовка <c>X-Zyun-Signature</c>.</param>
	/// <param name="projectSecret">Незахешований секрет проєкта.</param>
	/// <param name="body">Незмінені байти HTTP-тіла.</param>
	/// <returns><c>true</c>, якщо підпис коректний.</returns>
	public static bool Verify(string? signature, string projectSecret, ReadOnlySpan<byte> body)
	{
		if (string.IsNullOrWhiteSpace(signature))
		{
			return false;
		}

		var expected = Create(projectSecret, body);
		var expectedBytes = Encoding.UTF8.GetBytes(expected);
		var actualBytes = Encoding.UTF8.GetBytes(signature);
		return expectedBytes.Length == actualBytes.Length
			&& CryptographicOperations.FixedTimeEquals(expectedBytes, actualBytes);
	}
}
