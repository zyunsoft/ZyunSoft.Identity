using Microsoft.Extensions.Diagnostics.HealthChecks;

using StackExchange.Redis;

namespace ZyunSoft.Identity.Service.Infrastructure.Cache.Extensions;

internal static class ServiceCollectionExtensions
{
	private const string RedisConnectionStringName = "Redis";
	private static readonly string[] ReadyTags = ["ready"];

	internal static IServiceCollection AddCacheDependencies(this IServiceCollection services, IConfiguration configuration)
	{
		var redisConnectionString = configuration.GetConnectionString(RedisConnectionStringName);
		if (string.IsNullOrWhiteSpace(redisConnectionString))
		{
			_ = services.AddHealthChecks().AddCheck(
				"redis",
				static () => HealthCheckResult.Unhealthy("Рядок підключення 'Redis' не налаштований."),
				tags: ReadyTags);

			return services;
		}

		_ = services.AddSingleton<IConnectionMultiplexer>(_ => ConnectionMultiplexer.Connect(redisConnectionString));

		_ = services.AddHealthChecks().AddRedis(
			redisConnectionString,
			name: "redis",
			failureStatus: HealthStatus.Unhealthy,
			tags: ReadyTags);

		return services;
	}
}
