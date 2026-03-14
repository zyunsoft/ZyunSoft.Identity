using Microsoft.Extensions.Diagnostics.HealthChecks;

using RabbitMQ.Client;

namespace ZyunSoft.Identity.Service.Infrastructure.Messaging.Extensions;

internal static class ServiceCollectionExtensions
{
	private const string RabbitMqConnectionStringName = "RabbitMQ";
	private const string HealthCheckName = "rabbitmq";
	private static readonly string[] HealthCheckTags = ["ready"];
	private static readonly TimeSpan HealthCheckTimeout = TimeSpan.FromSeconds(5);

	internal static IServiceCollection AddMessagingDependencies(this IServiceCollection services, IConfiguration configuration)
	{
		var rabbitMqConnectionString = configuration.GetConnectionString(RabbitMqConnectionStringName);
		if (string.IsNullOrWhiteSpace(rabbitMqConnectionString))
		{
			_ = services.AddHealthChecks().AddCheck(
				HealthCheckName,
				static () => HealthCheckResult.Unhealthy("Рядок підключення 'RabbitMQ' не налаштований."),
				tags: HealthCheckTags);

			return services;
		}

		_ = services.AddSingleton(_ =>
		{
			ConnectionFactory factory = new()
			{
				Uri = new Uri(rabbitMqConnectionString)
			};

			return factory.CreateConnectionAsync().GetAwaiter().GetResult();
		});

		_ = services
			.AddHealthChecks()
			.AddRabbitMQ(
				factory: sp => sp.GetRequiredService<IConnection>(),
				name: HealthCheckName,
				failureStatus: HealthStatus.Unhealthy,
				tags: HealthCheckTags,
				timeout: HealthCheckTimeout);

		return services;
	}
}
