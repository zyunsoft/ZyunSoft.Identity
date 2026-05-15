using Microsoft.Extensions.Diagnostics.HealthChecks;

using RabbitMQ.Client;

namespace ZyunSoft.Identity.Service.Infrastructure.Messaging.Extensions;

internal static class ServiceCollectionExtensions
{
	private static class Names
	{
		internal static class ConnectionStrings
		{
			internal const string RabbitMq = "RabbitMQ";
		}

		internal static class HealthChecks
		{
			internal const string RabbitMq = "rabbitmq";
			internal const string ReadyTag = "ready";
			internal const int TimeoutSeconds = 5;
		}
	}

	private static readonly string[] HealthCheckTags = [Names.HealthChecks.ReadyTag];
	private static readonly TimeSpan HealthCheckTimeout = TimeSpan.FromSeconds(Names.HealthChecks.TimeoutSeconds);

	internal static IServiceCollection AddMessagingDependencies(this IServiceCollection services, IConfiguration configuration)
	{
		var rabbitMqConnectionString = configuration.GetConnectionString(Names.ConnectionStrings.RabbitMq)
			?? throw new InvalidOperationException($"Рядок підключення '{Names.ConnectionStrings.RabbitMq}' не знайдено.");
		_ = services.AddSingleton(_ =>
		{
			ConnectionFactory factory = new()
			{
				Uri = new(rabbitMqConnectionString)
			};

			return factory.CreateConnectionAsync().GetAwaiter().GetResult();
		});

		_ = services
			.AddHealthChecks()
			.AddRabbitMQ(
				factory: sp => sp.GetRequiredService<IConnection>(),
				name: Names.HealthChecks.RabbitMq,
				failureStatus: HealthStatus.Unhealthy,
				tags: HealthCheckTags,
				timeout: HealthCheckTimeout);

		return services;
	}
}
