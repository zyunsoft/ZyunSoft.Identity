using Microsoft.Extensions.Configuration;

using Microsoft.Extensions.DependencyInjection;

using Microsoft.Extensions.Diagnostics.HealthChecks;

using Npgsql;

namespace ZyunSoft.Identity.Service.Platform.Database.PostgreSql.Extensions;

internal static class ServiceCollectionExtensions
{
	private const string ConnectionStringName = "Postgres";
	private const string HealthCheckName = "postgres";
	private static readonly string[] HealthCheckTags = ["ready"];
	private static readonly TimeSpan HealthCheckTimeout = TimeSpan.FromSeconds(5);

	internal static IServiceCollection AddPostgreSqlDependencies(this IServiceCollection services, IConfiguration configuration)
	{
		ArgumentNullException.ThrowIfNull(services);
		ArgumentNullException.ThrowIfNull(configuration);

		var connectionString = configuration.GetConnectionString(ConnectionStringName)
			?? throw new InvalidOperationException($"Рядок підключення '{ConnectionStringName}' не знайдено.");

		_ = services.AddSingleton(_ => NpgsqlDataSource.Create(connectionString));
		_ = services.AddSingleton<PostgreSqlTransaction>();
		_ = services.AddHealthChecks().AddNpgSql(
			connectionString: connectionString,
			name: HealthCheckName,
			failureStatus: HealthStatus.Unhealthy,
			tags: HealthCheckTags,
			timeout: HealthCheckTimeout);

		return services;
	}
}
