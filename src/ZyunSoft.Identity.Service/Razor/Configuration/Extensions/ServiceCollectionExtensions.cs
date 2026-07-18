using ZyunSoft.Identity.Service.Razor.Configuration.Authentication.Extensions;

namespace ZyunSoft.Identity.Service.Razor.Configuration.Extensions;

/// <summary>
/// Розширення для реєстрації конфігурації Razor.
/// </summary>
internal static class ServiceCollectionExtensions
{
	/// <summary>
	/// Додає конфігураційні залежності Razor.
	/// </summary>
	/// <param name="services">Колекція сервісів.</param>
	/// <param name="configuration">Конфігурація застосунку.</param>
	/// <returns>Оновлена колекція сервісів.</returns>
	internal static IServiceCollection AddRazorConfigurationDependencies(
		this IServiceCollection services,
		IConfiguration configuration)
	{
		ArgumentNullException.ThrowIfNull(services);
		ArgumentNullException.ThrowIfNull(configuration);

		return services.AddRazorAuthenticationConfigurationDependencies(configuration);
	}
}
