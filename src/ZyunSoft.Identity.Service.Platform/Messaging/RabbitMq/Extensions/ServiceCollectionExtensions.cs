using Microsoft.Extensions.Configuration;

using Microsoft.Extensions.DependencyInjection;

using Microsoft.Extensions.Diagnostics.HealthChecks;

using RabbitMQ.Client;

namespace ZyunSoft.Identity.Service.Platform.Messaging.RabbitMq.Extensions;

internal static class ServiceCollectionExtensions
{
	private const string ConnectionStringName = "RabbitMQ";
	private const string HealthCheckName = "rabbitmq";
	private static readonly string[] HealthCheckTags = ["ready"];
	private static readonly TimeSpan HealthCheckTimeout = TimeSpan.FromSeconds(5);

	internal static IServiceCollection AddRabbitMqDependencies(this IServiceCollection services, IConfiguration configuration)
	{
		ArgumentNullException.ThrowIfNull(services);
		ArgumentNullException.ThrowIfNull(configuration);

		var connectionString = configuration.GetConnectionString(ConnectionStringName)
			?? throw new InvalidOperationException($"Рядок підключення '{ConnectionStringName}' не знайдено.");

		_ = services.AddSingleton(_ =>
		{
			ConnectionFactory factory = new() { Uri = new(connectionString) };
			return factory.CreateConnectionAsync().GetAwaiter().GetResult();
		});

		_ = services.AddHealthChecks().AddRabbitMQ(
			factory: sp => sp.GetRequiredService<IConnection>(),
			name: HealthCheckName,
			failureStatus: HealthStatus.Unhealthy,
			tags: HealthCheckTags,
			timeout: HealthCheckTimeout);

		return services;
	}
}
