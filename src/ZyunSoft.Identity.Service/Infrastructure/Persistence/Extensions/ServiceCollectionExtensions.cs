using Microsoft.Extensions.Diagnostics.HealthChecks;

using Npgsql;

using ZyunSoft.Identity.Service.Infrastructure.Persistence.Tables.Extensions;

namespace ZyunSoft.Identity.Service.Infrastructure.Persistence.Extensions;

/// <summary>
/// Розширення для реєстрації persistence-залежностей.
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
	/// Додає PostgreSQL та health checks для persistence-залежностей.
	/// </summary>
	/// <param name="services">Колекція сервісів.</param>
	/// <param name="configuration">Конфігурація застосунку.</param>
	/// <returns>Колекція сервісів.</returns>
	internal static IServiceCollection AddPersistenceDependencies(this IServiceCollection services, IConfiguration configuration)
	{
		ArgumentNullException.ThrowIfNull(services);
		ArgumentNullException.ThrowIfNull(configuration);

		AddPostgresDependencies(services, configuration);
		_ = services.AddPersistenceTablesDependencies();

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
