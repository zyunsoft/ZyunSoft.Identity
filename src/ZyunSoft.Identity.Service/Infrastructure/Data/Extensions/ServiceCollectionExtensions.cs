using Microsoft.Extensions.Diagnostics.HealthChecks;

using Npgsql;

using StackExchange.Redis;

using ZyunSoft.Identity.Service.Infrastructure.Data.Shared;
using ZyunSoft.Identity.Service.Infrastructure.Data.Tables.Extensions;

namespace ZyunSoft.Identity.Service.Infrastructure.Data.Extensions;

/// <summary>
/// Розширення для реєстрації data-залежностей.
/// </summary>
internal static class ServiceCollectionExtensions
{
	private static class Names
	{
		internal static class ConnectionStrings
		{
			internal const string Postgres = "Postgres";
			internal const string Redis = "Redis";
		}

		internal static class HealthChecks
		{
			internal const string Postgres = "postgres";
			internal const string Redis = "redis";
			internal const string ReadyTag = "ready";
			internal const int TimeoutSeconds = 5;
		}
	}

	private static readonly string[] HealthCheckTags = [Names.HealthChecks.ReadyTag];
	private static readonly TimeSpan HealthCheckTimeout = TimeSpan.FromSeconds(Names.HealthChecks.TimeoutSeconds);

	/// <summary>
	/// Додає PostgreSQL, Redis та health checks для data-залежностей.
	/// </summary>
	/// <param name="services">Колекція сервісів.</param>
	/// <param name="configuration">Конфігурація застосунку.</param>
	/// <returns>Колекція сервісів.</returns>
	internal static IServiceCollection AddDataDependencies(this IServiceCollection services, IConfiguration configuration)
	{
		ArgumentNullException.ThrowIfNull(services);
		ArgumentNullException.ThrowIfNull(configuration);

		_ = services.AddOptions<CacheOptions>()
			.Bind(configuration.GetSection(CacheOptions.SectionName));

		AddPostgresDependencies(services, configuration);
		AddRedisDependencies(services, configuration);
		_ = services.AddDataTablesDependencies();

		return services;
	}

	private static void AddPostgresDependencies(IServiceCollection services, IConfiguration configuration)
	{
		var postgresConnectionString = configuration.GetConnectionString(Names.ConnectionStrings.Postgres)
			?? throw new InvalidOperationException($"Рядок підключення '{Names.ConnectionStrings.Postgres}' не знайдено.");

		_ = services.AddSingleton(_ => NpgsqlDataSource.Create(postgresConnectionString));
		_ = services.AddSingleton<DatabaseConnectionFactory>();

		_ = services.AddHealthChecks()
			.AddNpgSql(
				connectionString: postgresConnectionString,
				name: Names.HealthChecks.Postgres,
				failureStatus: HealthStatus.Unhealthy,
				tags: HealthCheckTags,
				timeout: HealthCheckTimeout);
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
