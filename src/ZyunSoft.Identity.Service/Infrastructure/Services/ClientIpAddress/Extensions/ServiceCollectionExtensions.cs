using ZyunSoft.Identity.Service.Presentation.Razor.Services;

namespace ZyunSoft.Identity.Service.Infrastructure.Services.ClientIpAddress.Extensions;

/// <summary>
/// Розширення для реєстрації сервісу визначення IP клієнта.
/// </summary>
internal static class ServiceCollectionExtensions
{
	/// <summary>
	/// Додає сервіс визначення IP клієнта в контейнер.
	/// </summary>
	/// <param name="services">Колекція сервісів.</param>
	/// <returns>Колекція сервісів.</returns>
	internal static IServiceCollection AddInfrastructureServicesClientIpAddressDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		_ = services.AddHttpContextAccessor();
		_ = services.AddScoped<IClientIpAddressService, ClientIpAddressService>();

		return services;
	}
}
