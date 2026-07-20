namespace ZyunSoft.Identity.ApiClient.Contracts.Dtos.AuthFlow;

/// <summary>
/// Формат QR-коду для підтвердження auth flow у довіреному клієнті.
/// </summary>
public static class AuthFlowQrCode
{
	private const string Scheme = "zyun-identity";
	private const string Host = "auth-flow";

	/// <summary>
	/// Створює значення для QR-коду з одноразових даних auth flow.
	/// </summary>
	/// <param name="flow">Дані щойно створеного auth flow.</param>
	/// <returns>Значення для кодування у QR.</returns>
	public static string Create(AuthFlowStartDto flow)
	{
		ArgumentNullException.ThrowIfNull(flow);
		ArgumentException.ThrowIfNullOrWhiteSpace(flow.Secret);

		UriBuilder builder = new(Scheme, Host, -1, flow.FlowId.ToString("D"))
		{
			Query = $"flowSecret={Uri.EscapeDataString(flow.Secret)}"
		};
		return builder.Uri.OriginalString;
	}

	/// <summary>
	/// Намагається прочитати одноразові дані auth flow зі сканованого QR-коду.
	/// </summary>
	/// <param name="value">Сканований текст.</param>
	/// <param name="flow">Розпізнані дані flow.</param>
	/// <returns>True, якщо текст має очікуваний формат.</returns>
	public static bool TryParse(string? value, out AuthFlowStartDto? flow)
	{
		flow = null;
		if (!Uri.TryCreate(value, UriKind.Absolute, out Uri? uri)
			|| !string.Equals(uri.Scheme, Scheme, StringComparison.Ordinal)
			|| !string.Equals(uri.Host, Host, StringComparison.Ordinal)
			|| !Guid.TryParse(uri.AbsolutePath.Trim('/'), out Guid flowId))
		{
			return false;
		}

		var secret = GetQueryValue(uri, "flowSecret");
		if (string.IsNullOrWhiteSpace(secret))
		{
			return false;
		}

		flow = new AuthFlowStartDto(flowId, secret);
		return true;
	}

	private static string? GetQueryValue(Uri uri, string key)
	{
		foreach (var part in uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
		{
			var pair = part.Split('=', 2, StringSplitOptions.None);
			if (pair.Length == 2 && string.Equals(Uri.UnescapeDataString(pair[0]), key, StringComparison.Ordinal))
			{
				return Uri.UnescapeDataString(pair[1]);
			}
		}

		return null;
	}
}
