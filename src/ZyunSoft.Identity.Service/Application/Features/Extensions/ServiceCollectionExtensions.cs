using ZyunSoft.Identity.Service.Application.Features.Auth.Extensions;
using ZyunSoft.Identity.Service.Application.Features.User.Extensions;

namespace ZyunSoft.Identity.Service.Application.Features.Extensions;

/// <summary>
/// Розширення для реєстрації feature-сервісів application-шару.
/// </summary>
internal static class ServiceCollectionExtensions
{
	/// <summary>
	/// Додає feature-сервіси application-шару в контейнер.
	/// </summary>
	/// <param name="services">Колекція сервісів.</param>
	/// <returns>Колекція сервісів.</returns>
	internal static IServiceCollection AddApplicationFeaturesDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		_ = services.AddApplicationFeaturesAuthDependencies();
		_ = services.AddApplicationFeaturesUserDependencies();

		return services;
	}
}
