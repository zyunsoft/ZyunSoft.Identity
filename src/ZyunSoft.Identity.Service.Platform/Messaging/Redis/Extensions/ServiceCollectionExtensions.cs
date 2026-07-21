using Microsoft.Extensions.DependencyInjection;

namespace ZyunSoft.Identity.Service.Platform.Messaging.Redis.Extensions;

internal static class ServiceCollectionExtensions
{
	internal static IServiceCollection AddRedisMessagingDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);
		_ = services.AddSingleton<RedisPubSub>();
		return services;
	}
}
