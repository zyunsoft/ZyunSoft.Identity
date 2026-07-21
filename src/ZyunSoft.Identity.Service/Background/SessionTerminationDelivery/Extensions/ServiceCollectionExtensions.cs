namespace ZyunSoft.Identity.Service.Background.SessionTerminationDelivery.Extensions;

internal static class ServiceCollectionExtensions
{
	internal static IServiceCollection AddSessionTerminationDeliveryBackgroundService(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		_ = services.AddHostedService<SessionTerminationDeliveryBackgroundService>();
		return services;
	}
}
