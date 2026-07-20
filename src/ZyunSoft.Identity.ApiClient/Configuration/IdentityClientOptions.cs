namespace ZyunSoft.Identity.ApiClient.Configuration;

/// <summary>
/// Налаштування підключення до ZyunSoft Identity.
/// </summary>
public sealed class IdentityClientOptions
{
	/// <summary>
	/// Базова адреса сервісу Identity.
	/// </summary>
	public Uri? BaseAddress { get; set; }

	/// <summary>
	/// Зовнішній UUID ідентифікатор проєкта.
	/// </summary>
	public Guid ProjectExternalId { get; set; }

	/// <summary>
	/// Секрет проєкта.
	/// </summary>
	public string? ProjectSecret { get; set; }
}
