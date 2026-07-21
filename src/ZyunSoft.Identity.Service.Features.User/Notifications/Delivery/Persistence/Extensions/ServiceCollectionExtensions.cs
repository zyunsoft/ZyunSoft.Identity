using Microsoft.Extensions.DependencyInjection;

namespace ZyunSoft.Identity.Service.Features.User.Notifications.Delivery.Persistence.Extensions;

internal static class ServiceCollectionExtensions
{
	internal static IServiceCollection AddUserNotificationDeliveryPersistenceDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);
		_ = services.AddScoped<UserNotificationDeliveryRepository, UserNotificationDeliveryPersistence>();
		return services;
	}
}
