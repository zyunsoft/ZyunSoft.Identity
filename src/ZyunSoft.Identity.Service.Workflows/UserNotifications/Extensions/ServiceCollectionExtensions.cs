using Microsoft.Extensions.DependencyInjection;

namespace ZyunSoft.Identity.Service.Workflows.UserNotifications.Extensions;

internal static class ServiceCollectionExtensions
{
	internal static IServiceCollection AddUserNotificationWorkflows(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);
		_ = services.AddScoped<EnqueueProviderChangedNotificationWorkflow>();
		_ = services.AddScoped<EnqueueSessionCreatedNotificationWorkflow>();
		_ = services.AddScoped<EnqueueAuthorizationRequestReceivedNotificationWorkflow>();
		_ = services.AddScoped<ProcessUserNotificationDeliveryWorkflow>();
		_ = services.AddScoped<TerminateSessionFromTelegramWorkflow>();
		return services;
	}
}
