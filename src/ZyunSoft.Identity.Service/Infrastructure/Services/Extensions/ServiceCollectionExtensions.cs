using ZyunSoft.Identity.Service.Infrastructure.Services.Auth.Extensions;
using ZyunSoft.Identity.Service.Infrastructure.Services.ClientIpAddress.Extensions;
using ZyunSoft.Identity.Service.Infrastructure.Services.Fingerprint.Extensions;
using ZyunSoft.Identity.Service.Infrastructure.Services.User.Extensions;

namespace ZyunSoft.Identity.Service.Infrastructure.Services.Extensions;

/// <summary>
/// Розширення для реєстрації сервісів інфраструктурного шару.
/// </summary>
internal static class ServiceCollectionExtensions
{
	/// <summary>
	/// Додає сервіси інфраструктурного шару в контейнер.
	/// </summary>
	/// <param name="services">Колекція сервісів.</param>
	/// <param name="configuration">Конфігурація.</param>
	/// <returns>Колекція сервісів.</returns>
	internal static IServiceCollection AddServicesDependencies(this IServiceCollection services, IConfiguration configuration)
	{
		ArgumentNullException.ThrowIfNull(services);
		ArgumentNullException.ThrowIfNull(configuration);

		_ = services.AddInfrastructureServicesFingerprintDependencies();
		_ = services.AddInfrastructureServicesClientIpAddressDependencies();
		_ = services.AddInfrastructureServicesAuthDependencies();
		_ = services.AddInfrastructureServicesUserDependencies();

		return services;
	}
}
