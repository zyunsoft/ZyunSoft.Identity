using ZyunSoft.Identity.ApiClient.Contracts.Delivery;

namespace ZyunSoft.Identity.ApiClient.Contracts.AuthFlow;

/// <summary>Створює та перевіряє підпис webhook доставки auth flow.</summary>
public static class AuthFlowDeliveryWebhookSignature
{
	/// <summary>Створює значення заголовка <c>X-Zyun-Identity-Signature</c>.</summary>
	/// <param name="projectSecret">Незахешований секрет проєкта.</param>
	/// <param name="body">Незмінені байти HTTP-тіла.</param>
	/// <returns>Значення підпису у форматі <c>sha256=&lt;hex&gt;</c>.</returns>
	public static string Create(string projectSecret, ReadOnlySpan<byte> body)
	{
		return ProjectDeliveryWebhookSignature.Create(projectSecret, body);
	}

	/// <summary>Створює підпис із SHA-256 хешу секрету проєкта.</summary>
	/// <param name="projectSecretHash">Нормалізований SHA-256 хеш секрету проєкта.</param>
	/// <param name="body">Незмінені байти HTTP-тіла.</param>
	/// <returns>Значення підпису у форматі <c>sha256=&lt;hex&gt;</c>.</returns>
	public static string CreateFromSecretHash(string projectSecretHash, ReadOnlySpan<byte> body)
	{
		return ProjectDeliveryWebhookSignature.CreateFromSecretHash(projectSecretHash, body);
	}

	/// <summary>Перевіряє значення заголовка підпису в сталому часі.</summary>
	/// <param name="signature">Значення заголовка <c>X-Zyun-Identity-Signature</c>.</param>
	/// <param name="projectSecret">Незахешований секрет проєкта.</param>
	/// <param name="body">Незмінені байти HTTP-тіла.</param>
	/// <returns><c>true</c>, якщо підпис коректний.</returns>
	public static bool Verify(string? signature, string projectSecret, ReadOnlySpan<byte> body)
	{
		return ProjectDeliveryWebhookSignature.Verify(signature, projectSecret, body);
	}
}
