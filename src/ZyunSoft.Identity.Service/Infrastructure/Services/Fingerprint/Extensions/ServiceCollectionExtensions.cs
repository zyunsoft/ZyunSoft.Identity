using ZyunSoft.Identity.Service.Application.Services;

namespace ZyunSoft.Identity.Service.Infrastructure.Services.Fingerprint.Extensions;

/// <summary>
/// Розширення для реєстрації сервісів створення fingerprint.
/// </summary>
internal static class ServiceCollectionExtensions
{
	/// <summary>
	/// Додає fingerprint-сервіси в контейнер.
	/// </summary>
	/// <param name="services">Колекція сервісів.</param>
	/// <returns>Колекція сервісів.</returns>
	internal static IServiceCollection AddInfrastructureServicesFingerprintDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		_ = services.AddSingleton<IFingerprintService, FingerprintService>();

		return services;
	}
}
