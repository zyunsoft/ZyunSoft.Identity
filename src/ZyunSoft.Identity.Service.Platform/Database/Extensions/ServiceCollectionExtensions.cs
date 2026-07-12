using Microsoft.Extensions.Configuration;

using Microsoft.Extensions.DependencyInjection;

using ZyunSoft.Identity.Service.Platform.Database.PostgreSql.Extensions;

namespace ZyunSoft.Identity.Service.Platform.Database.Extensions;

/// <summary>
/// Розширення для реєстрації database-залежностей.
/// </summary>
internal static class ServiceCollectionExtensions
{
	/// <summary>
	/// Додає PostgreSQL та health checks для database-залежностей.
	/// </summary>
	/// <param name="services">Колекція сервісів.</param>
	/// <param name="configuration">Конфігурація застосунку.</param>
	/// <returns>Колекція сервісів.</returns>
	internal static IServiceCollection AddDatabaseDependencies(this IServiceCollection services, IConfiguration configuration)
	{
		ArgumentNullException.ThrowIfNull(services);
		ArgumentNullException.ThrowIfNull(configuration);

		return services.AddPostgreSqlDependencies(configuration);
	}
}
