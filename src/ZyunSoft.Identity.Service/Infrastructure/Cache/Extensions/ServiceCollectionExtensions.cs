using Microsoft.Extensions.Diagnostics.HealthChecks;

using StackExchange.Redis;

namespace ZyunSoft.Identity.Service.Infrastructure.Cache.Extensions;

internal static class ServiceCollectionExtensions
{
	private const string RedisConnectionStringName = "Redis";
	private const string HealthCheckName = "redis";
	private static readonly string[] HealthCheckTags = ["ready"];
	private static readonly TimeSpan HealthCheckTimeout = TimeSpan.FromSeconds(5);

	internal static IServiceCollection AddCacheDependencies(this IServiceCollection services, IConfiguration configuration)
	{
		var redisConnectionString = configuration.GetConnectionString(RedisConnectionStringName);
		if (string.IsNullOrWhiteSpace(redisConnectionString))
		{
			_ = services.AddHealthChecks().AddCheck(
				HealthCheckName,
				static () => HealthCheckResult.Unhealthy("Рядок підключення 'Redis' не налаштований."),
				tags: HealthCheckTags);

			return services;
		}

		_ = services.AddSingleton<IConnectionMultiplexer>(_ => ConnectionMultiplexer.Connect(redisConnectionString));

		_ = services
			.AddHealthChecks()
			.AddRedis(
				connectionMultiplexerFactory: sp => sp.GetRequiredService<IConnectionMultiplexer>(),
				name: HealthCheckName,
				failureStatus: HealthStatus.Unhealthy,
				tags: HealthCheckTags,
				timeout: HealthCheckTimeout);

		return services;
	}
}
