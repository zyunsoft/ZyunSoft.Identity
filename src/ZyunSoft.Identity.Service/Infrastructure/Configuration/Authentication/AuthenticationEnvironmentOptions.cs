namespace ZyunSoft.Identity.Service.Infrastructure.Configuration.Authentication;

/// <summary>
/// Налаштування автентифікації з environment змінних.
/// </summary>
public sealed class AuthenticationEnvironmentOptions
{
	/// <summary>
	/// Зовнішній ідентифікатор системного проєкта.
	/// </summary>
	public Guid ProjectExternalId { get; set; }
}
