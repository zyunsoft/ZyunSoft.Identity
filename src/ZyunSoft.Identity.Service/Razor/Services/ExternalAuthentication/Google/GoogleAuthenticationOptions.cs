namespace ZyunSoft.Identity.Service.Razor.Services.ExternalAuthentication.Google;

/// <summary>
/// Налаштування Google OpenID Connect.
/// </summary>
internal sealed class GoogleAuthenticationOptions
{
	/// <summary>
	/// Ідентифікатор Google OAuth-клієнта.
	/// </summary>
	public string? ClientId { get; set; }

	/// <summary>
	/// Секрет Google OAuth-клієнта.
	/// </summary>
	public string? ClientSecret { get; set; }
}
