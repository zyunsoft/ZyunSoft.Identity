using ZyunSoft.Identity.Service.Razor.Configuration.Authentication.Extensions;
using ZyunSoft.Identity.Service.Razor.Middlewares.Extensions;
using ZyunSoft.Identity.Service.Razor.Services.Extensions;

namespace ZyunSoft.Identity.Service.Razor.Extensions;

/// <summary>
/// Розширення для реєстрації сервісів presentation-HTTP шару.
/// </summary>
internal static class ServiceCollectionExtensions
{
	/// <summary>
	/// Додає сервіси presentation-HTTP шару в контейнер.
	/// </summary>
	/// <param name="services">Колекція сервісів.</param>
	/// <param name="configuration">Конфігурація застосунку.</param>
	/// <returns>Колекція сервісів.</returns>
	internal static IServiceCollection AddPresentationRazorDependencies(this IServiceCollection services, IConfiguration configuration)
	{
		ArgumentNullException.ThrowIfNull(services);
		ArgumentNullException.ThrowIfNull(configuration);

		_ = services.AddAuthenticationConfigurationDependencies(configuration);
		_ = services.AddRazorMiddlewaresDependencies();
		_ = services.AddPresentationRazorServicesDependencies();

		return services;
	}
}
