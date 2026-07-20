using ZyunSoft.Identity.Service.Razor.Configuration.Extensions;
using ZyunSoft.Identity.Service.Razor.Middlewares.Extensions;
using ZyunSoft.Identity.Service.Razor.Services.Extensions;

namespace ZyunSoft.Identity.Service.Razor.Extensions;

/// <summary>
/// Розширення для реєстрації Razor-залежностей.
/// </summary>
internal static class ServiceCollectionExtensions
{
	/// <summary>
	/// Додає Razor-залежності в контейнер.
	/// </summary>
	/// <param name="services">Колекція сервісів.</param>
	/// <param name="configuration">Конфігурація застосунку.</param>
	/// <returns>Колекція сервісів.</returns>
	internal static IServiceCollection AddRazorDependencies(this IServiceCollection services, IConfiguration configuration)
	{
		ArgumentNullException.ThrowIfNull(services);
		ArgumentNullException.ThrowIfNull(configuration);

		_ = services.AddRazorConfigurationDependencies(configuration);
		_ = services.AddRazorMiddlewaresDependencies();
		_ = services.AddRazorServicesDependencies(configuration);

		return services;
	}
}
