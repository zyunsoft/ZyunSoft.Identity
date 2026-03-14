using Microsoft.Extensions.Diagnostics.HealthChecks;

using Npgsql;

namespace ZyunSoft.Identity.Service.Infrastructure.Data.Extensions;

internal static class ServiceCollectionExtensions
{
	private const string PostgresConnectionStringName = "Postgres";
	private const string HealthCheckName = "postgres";
	private static readonly string[] HealthCheckTags = ["ready"];
	private static readonly TimeSpan HealthCheckTimeout = TimeSpan.FromSeconds(5);

	internal static IServiceCollection AddDataDependencies(this IServiceCollection services, IConfiguration configuration)
	{
		var postgresConnectionString = configuration.GetConnectionString(PostgresConnectionStringName);
		if (string.IsNullOrWhiteSpace(postgresConnectionString))
		{
			_ = services.AddHealthChecks().AddCheck(
				HealthCheckName,
				static () => HealthCheckResult.Unhealthy("Рядок підключення 'Postgres' не налаштований."),
				tags: HealthCheckTags);

			return services;
		}

		_ = services.AddSingleton(_ => new NpgsqlDataSourceBuilder(postgresConnectionString).Build());

		_ = services
			.AddHealthChecks()
			.AddNpgSql(
				dbDataSourceFactory: sp => sp.GetRequiredService<NpgsqlDataSource>(),
				name: HealthCheckName,
				failureStatus: HealthStatus.Unhealthy,
				tags: HealthCheckTags,
				timeout: HealthCheckTimeout);

		return services;
	}
}
