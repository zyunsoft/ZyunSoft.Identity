namespace ZyunSoft.Identity.Service.Infrastructure.Configuration.Google;

/// <summary>
/// Налаштування Google-автентифікації з environment змінних.
/// </summary>
public sealed class GoogleEnvironmentOptions
{
	/// <summary>
	/// Ідентифікатор клієнта Google.
	/// </summary>
	public string ClientId { get; set; } = string.Empty;

	/// <summary>
	/// Секрет клієнта Google.
	/// </summary>
	public string ClientSecret { get; set; } = string.Empty;
}
