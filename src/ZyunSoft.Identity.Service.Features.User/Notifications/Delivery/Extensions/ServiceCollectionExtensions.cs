using Microsoft.Extensions.DependencyInjection;

using ZyunSoft.Identity.Service.Features.User.Notifications.Delivery.Persistence.Extensions;

namespace ZyunSoft.Identity.Service.Features.User.Notifications.Delivery.Extensions;

internal static class ServiceCollectionExtensions
{
	internal static IServiceCollection AddUserNotificationDeliveryDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);
		return services.AddUserNotificationDeliveryPersistenceDependencies();
	}
}
