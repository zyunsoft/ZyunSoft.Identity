using System.Security.Cryptography;
using System.Text;

namespace ZyunSoft.Identity.ApiClient.Contracts.Delivery;

/// <summary>Створює та перевіряє підпис webhook інтеграційної доставки.</summary>
public static class ProjectDeliveryWebhookSignature
{
	private const string Prefix = "sha256=";

	/// <summary>Створює підпис із незахешованого секрету проєкта.</summary>
	public static string Create(string projectSecret, ReadOnlySpan<byte> body)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(projectSecret);

		var secretBytes = Encoding.UTF8.GetBytes(projectSecret);
		var secretHash = SHA256.HashData(secretBytes);
		return CreateFromSecretHash(Convert.ToHexStringLower(secretHash), body);
	}

	/// <summary>Створює підпис із SHA-256 хешу секрету проєкта.</summary>
	public static string CreateFromSecretHash(string projectSecretHash, ReadOnlySpan<byte> body)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(projectSecretHash);

		var key = Encoding.UTF8.GetBytes(projectSecretHash);
		var signature = HMACSHA256.HashData(key, body);
		return $"{Prefix}{Convert.ToHexStringLower(signature)}";
	}

	/// <summary>Перевіряє підпис у сталому часі.</summary>
	public static bool Verify(string? signature, string projectSecret, ReadOnlySpan<byte> body)
	{
		if (string.IsNullOrWhiteSpace(signature))
		{
			return false;
		}

		var expectedBytes = Encoding.UTF8.GetBytes(Create(projectSecret, body));
		var actualBytes = Encoding.UTF8.GetBytes(signature);
		return expectedBytes.Length == actualBytes.Length
			&& CryptographicOperations.FixedTimeEquals(expectedBytes, actualBytes);
	}
}
