using ZyunSoft.Identity.Service.Domain.Auth.Services;

namespace ZyunSoft.Identity.Service.Infrastructure.Services.Auth.Extensions;

/// <summary>
/// Розширення для реєстрації auth-сервісів інфраструктурного шару.
/// </summary>
internal static class ServiceCollectionExtensions
{
	/// <summary>
	/// Додає auth-сервіси в контейнер.
	/// </summary>
	/// <param name="services">Колекція сервісів.</param>
	/// <returns>Колекція сервісів.</returns>
	internal static IServiceCollection AddInfrastructureServicesAuthDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		_ = services.AddSingleton<IFingerprintService, FingerprintService>();

		return services;
	}
}
