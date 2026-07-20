namespace ZyunSoft.Identity.Service.Http.Turnstile;

/// <summary>
/// Перевіряє одноразові токени Cloudflare Turnstile на сервері.
/// </summary>
public sealed class TurnstileVerificationService(
	IHttpClientFactory httpClientFactory,
	TurnstileOptions options,
	IHttpContextAccessor httpContextAccessor)
{
	private const string ClientName = "Turnstile";
	private const string VerificationPath = "turnstile/v0/siteverify";

	/// <summary>
	/// Перевіряє токен для конкретної дії форми.
	/// </summary>
	/// <param name="token">Одноразовий токен віджета.</param>
	/// <param name="action">Очікувана дія віджета.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns><see langword="true"/>, якщо перевірка пройдена або вимкнена.</returns>
	public async Task<bool> VerifyAsync(string? token, string action, CancellationToken cancellationToken)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(action);

		if (!options.Enabled)
		{
			return true;
		}
		if (string.IsNullOrWhiteSpace(token))
		{
			return false;
		}

		Dictionary<string, string> values = new()
		{
			["secret"] = options.SecretKey!,
			["response"] = token
		};
		var remoteIpAddress = httpContextAccessor.HttpContext?.Connection.RemoteIpAddress?.ToString();
		if (!string.IsNullOrWhiteSpace(remoteIpAddress))
		{
			values.Add("remoteip", remoteIpAddress);
		}

		using FormUrlEncodedContent content = new(values);
		HttpClient client = httpClientFactory.CreateClient(ClientName);
		using HttpResponseMessage response = await client.PostAsync(VerificationPath, content, cancellationToken);
		if (!response.IsSuccessStatusCode)
		{
			return false;
		}

		TurnstileVerificationResponse? result = await response.Content.ReadFromJsonAsync<TurnstileVerificationResponse>(cancellationToken);
		return result?.Success == true && string.Equals(result.Action, action, StringComparison.Ordinal);
	}

	private sealed class TurnstileVerificationResponse
	{
		public bool Success { get; init; }

		public string? Action { get; init; }
	}
}
