namespace ZyunSoft.Identity.Service.Http.Turnstile;

/// <summary>
/// Налаштування Cloudflare Turnstile.
/// </summary>
public sealed class TurnstileOptions
{
	/// <summary>Чи увімкнено перевірку Turnstile.</summary>
	public bool Enabled { get; init; }

	/// <summary>Відкритий ключ віджета.</summary>
	public string? SiteKey { get; init; }

	/// <summary>Секретний ключ серверної перевірки.</summary>
	public string? SecretKey { get; init; }
}
