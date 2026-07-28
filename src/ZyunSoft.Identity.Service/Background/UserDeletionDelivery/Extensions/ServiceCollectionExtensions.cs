namespace ZyunSoft.Identity.Service.Background.UserDeletionDelivery.Extensions;

internal static class ServiceCollectionExtensions
{
	internal static IServiceCollection AddUserDeletionDeliveryBackgroundService(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		_ = services.AddHostedService<UserDeletionDeliveryBackgroundService>();
		return services;
	}
}
