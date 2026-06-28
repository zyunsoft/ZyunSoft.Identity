using ZyunSoft.Identity.Service.Presentation.Razor.Middlewares.Extensions;
using ZyunSoft.Identity.Service.Presentation.Razor.Services.Extensions;

namespace ZyunSoft.Identity.Service.Presentation.Razor.Extensions;

/// <summary>
/// Розширення для реєстрації сервісів presentation-HTTP шару.
/// </summary>
internal static class ServiceCollectionExtensions
{
	/// <summary>
	/// Додає сервіси presentation-HTTP шару в контейнер.
	/// </summary>
	/// <param name="services">Колекція сервісів.</param>
	/// <returns>Колекція сервісів.</returns>
	internal static IServiceCollection AddPresentationRazorDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		_ = services.AddRazorMiddlewaresDependencies();
		_ = services.AddPresentationRazorServicesDependencies();

		return services;
	}
}
