using Microsoft.Extensions.Diagnostics.HealthChecks;

using RabbitMQ.Client;

namespace ZyunSoft.Identity.Service.Infrastructure.Messaging.Extensions;

internal static class ServiceCollectionExtensions
{
	private const string RabbitMqConnectionStringName = "RabbitMQ";
	private static readonly string[] ReadyTags = ["ready"];

	internal static IServiceCollection AddMessagingDependencies(this IServiceCollection services, IConfiguration configuration)
	{
		var rabbitMqConnectionString = configuration.GetConnectionString(RabbitMqConnectionStringName);
		if (string.IsNullOrWhiteSpace(rabbitMqConnectionString))
		{
			_ = services.AddHealthChecks().AddCheck(
				"rabbitmq",
				static () => HealthCheckResult.Unhealthy("Рядок підключення 'RabbitMQ' не налаштований."),
				tags: ReadyTags);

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

		_ = services.AddHealthChecks().AddRabbitMQ(
			sp => sp.GetRequiredService<IConnection>(),
			name: "rabbitmq",
			failureStatus: HealthStatus.Unhealthy,
			tags: ReadyTags);

		return services;
	}
}
