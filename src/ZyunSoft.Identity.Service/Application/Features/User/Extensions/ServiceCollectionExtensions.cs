namespace ZyunSoft.Identity.Service.Application.Features.User.Extensions;

/// <summary>
/// Розширення для реєстрації user feature-сервісів application-шару.
/// </summary>
internal static class ServiceCollectionExtensions
{
	/// <summary>
	/// Додає user feature-сервіси application-шару в контейнер.
	/// </summary>
	/// <param name="services">Колекція сервісів.</param>
	/// <returns>Колекція сервісів.</returns>
	internal static IServiceCollection AddApplicationFeaturesUserDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		return services;
	}
}
