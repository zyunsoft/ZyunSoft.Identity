using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace ZyunSoft.Identity.Service.Infrastructure.Data.Extensions;

internal static class ServiceCollectionExtensions
{
	private const string PostgresConnectionStringName = "Postgres";
	private static readonly string[] ReadyTags = ["ready"];

	internal static IServiceCollection AddDataDependencies(this IServiceCollection services, IConfiguration configuration)
	{
		var postgresConnectionString = configuration.GetConnectionString(PostgresConnectionStringName);
		if (string.IsNullOrWhiteSpace(postgresConnectionString))
		{
			_ = services.AddHealthChecks().AddCheck(
				"postgres",
				static () => HealthCheckResult.Unhealthy("Рядок підключення 'Postgres' не налаштований."),
				tags: ReadyTags);

			return services;
		}

		_ = services.AddHealthChecks().AddNpgSql(
			postgresConnectionString,
			name: "postgres",
			failureStatus: HealthStatus.Unhealthy,
			tags: ReadyTags);

		return services;
	}
}
