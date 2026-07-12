using Microsoft.Extensions.Configuration;

using Microsoft.Extensions.DependencyInjection;

using ZyunSoft.Identity.Service.Platform.Cache.Redis.Extensions;

namespace ZyunSoft.Identity.Service.Platform.Cache.Extensions;

/// <summary>
/// Розширення для реєстрації cache-залежностей.
/// </summary>
internal static class ServiceCollectionExtensions
{
	/// <summary>
	/// Додає Redis та health checks для кеш-залежностей.
	/// </summary>
	/// <param name="services">Колекція сервісів.</param>
	/// <param name="configuration">Конфігурація застосунку.</param>
	/// <returns>Колекція сервісів.</returns>
	internal static IServiceCollection AddCacheDependencies(this IServiceCollection services, IConfiguration configuration)
	{
		ArgumentNullException.ThrowIfNull(services);
		ArgumentNullException.ThrowIfNull(configuration);

		_ = services.AddOptions<CacheOptions>()
			.Bind(configuration.GetSection(CacheOptions.SectionName));

		return services.AddRedisDependencies(configuration);
	}
}
