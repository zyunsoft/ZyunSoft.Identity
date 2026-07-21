using Microsoft.Extensions.DependencyInjection;

using ZyunSoft.Identity.Service.Features.User.Notifications.Delivery.Extensions;
using ZyunSoft.Identity.Service.Features.User.Notifications.Persistence.Extensions;

namespace ZyunSoft.Identity.Service.Features.User.Notifications.Extensions;

internal static class ServiceCollectionExtensions
{
	internal static IServiceCollection AddUserNotificationDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);
		_ = services.AddScoped<UserNotificationSubscriptionManager>();
		return services
			.AddUserNotificationPersistenceDependencies()
			.AddUserNotificationDeliveryDependencies();
	}
}
