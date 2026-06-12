using Microsoft.Extensions.Diagnostics.HealthChecks;

using Npgsql;

namespace ZyunSoft.Identity.Service.Infrastructure.Database.Extensions;

/// <summary>
/// Розширення для реєстрації database-залежностей.
/// </summary>
internal static class ServiceCollectionExtensions
{
	private static class Names
	{
		internal static class ConnectionStrings
		{
			internal const string Postgres = "Postgres";
		}

		internal static class HealthChecks
		{
			internal const string Postgres = "postgres";
			internal const string ReadyTag = "ready";
			internal const int TimeoutSeconds = 5;
		}
	}

	private static readonly string[] HealthCheckTags = [Names.HealthChecks.ReadyTag];
	private static readonly TimeSpan HealthCheckTimeout = TimeSpan.FromSeconds(Names.HealthChecks.TimeoutSeconds);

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

		AddPostgresDependencies(services, configuration);

		return services;
	}

	private static void AddPostgresDependencies(IServiceCollection services, IConfiguration configuration)
	{
		var postgresConnectionString = configuration.GetConnectionString(Names.ConnectionStrings.Postgres)
			?? throw new InvalidOperationException($"Рядок підключення '{Names.ConnectionStrings.Postgres}' не знайдено.");

		_ = services.AddSingleton(_ => NpgsqlDataSource.Create(postgresConnectionString));

		_ = services.AddHealthChecks()
			.AddNpgSql(
				connectionString: postgresConnectionString,
				name: Names.HealthChecks.Postgres,
				failureStatus: HealthStatus.Unhealthy,
				tags: HealthCheckTags,
				timeout: HealthCheckTimeout);
	}
}
