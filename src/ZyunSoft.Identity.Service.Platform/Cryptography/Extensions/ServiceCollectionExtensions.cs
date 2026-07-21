using Microsoft.Extensions.DependencyInjection;

namespace ZyunSoft.Identity.Service.Platform.Cryptography.Extensions;

/// <summary>
/// Розширення для реєстрації криптографічних залежностей.
/// </summary>
internal static class ServiceCollectionExtensions
{
	/// <summary>
	/// Додає криптографічні залежності в контейнер.
	/// </summary>
	/// <param name="services">Колекція сервісів.</param>
	/// <returns>Колекція сервісів.</returns>
	internal static IServiceCollection AddCryptographyDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		return services;
	}
}
