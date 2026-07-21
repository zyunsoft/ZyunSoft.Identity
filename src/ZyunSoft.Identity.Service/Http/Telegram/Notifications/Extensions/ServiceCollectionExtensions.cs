using ZyunSoft.Identity.Service.Workflows.UserNotifications;

namespace ZyunSoft.Identity.Service.Http.Telegram.Notifications.Extensions;

internal static class ServiceCollectionExtensions
{
	internal static IServiceCollection AddTelegramUserNotificationDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);
		_ = services.AddScoped<UserNotificationSender, TelegramUserNotificationSender>();
		return services;
	}
}
