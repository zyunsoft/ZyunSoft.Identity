using Microsoft.Extensions.Diagnostics.HealthChecks;

using StackExchange.Redis;

using ZyunSoft.Identity.Service.Infrastructure.Serialization.Extensions;

namespace ZyunSoft.Identity.Service.Infrastructure.Cache.Extensions;

/// <summary>
/// Розширення для реєстрації cache-залежностей.
/// </summary>
internal static class ServiceCollectionExtensions
{
	private static class Names
	{
		internal static class ConnectionStrings
		{
			internal const string Redis = "Redis";
		}

		internal static class HealthChecks
		{
			internal const string Redis = "redis";
			internal const string ReadyTag = "ready";
			internal const int TimeoutSeconds = 5;
		}
	}

	private static readonly string[] HealthCheckTags = [Names.HealthChecks.ReadyTag];
	private static readonly TimeSpan HealthCheckTimeout = TimeSpan.FromSeconds(Names.HealthChecks.TimeoutSeconds);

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

		_ = services.AddSerializationDependencies();

		AddRedisDependencies(services, configuration);

		return services;
	}

	private static void AddRedisDependencies(IServiceCollection services, IConfiguration configuration)
	{
		var redisConnectionString = configuration.GetConnectionString(Names.ConnectionStrings.Redis)
			?? throw new InvalidOperationException($"Рядок підключення '{Names.ConnectionStrings.Redis}' не знайдено.");

		_ = services.AddSingleton<IConnectionMultiplexer>(_ => ConnectionMultiplexer.Connect(redisConnectionString));

		_ = services.AddHealthChecks()
			.AddRedis(
				connectionMultiplexerFactory: sp => sp.GetRequiredService<IConnectionMultiplexer>(),
				name: Names.HealthChecks.Redis,
				failureStatus: HealthStatus.Unhealthy,
				tags: HealthCheckTags,
				timeout: HealthCheckTimeout);
	}
}
