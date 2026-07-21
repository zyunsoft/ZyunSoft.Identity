namespace ZyunSoft.Identity.Service.Background.UserNotificationDelivery.Extensions;

internal static class ServiceCollectionExtensions
{
	internal static IServiceCollection AddUserNotificationDeliveryBackgroundService(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		_ = services.AddHostedService<UserNotificationDeliveryBackgroundService>();
		return services;
	}
}
