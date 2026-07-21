using Microsoft.Extensions.Configuration;

using Microsoft.Extensions.DependencyInjection;

using ZyunSoft.Identity.Service.Platform.Messaging.RabbitMq.Extensions;
using ZyunSoft.Identity.Service.Platform.Messaging.Redis.Extensions;

namespace ZyunSoft.Identity.Service.Platform.Messaging.Extensions;

internal static class ServiceCollectionExtensions
{
	internal static IServiceCollection AddMessagingDependencies(this IServiceCollection services, IConfiguration configuration)
	{
		ArgumentNullException.ThrowIfNull(services);
		ArgumentNullException.ThrowIfNull(configuration);

		return services
			.AddRabbitMqDependencies(configuration)
			.AddRedisMessagingDependencies();
	}
}
