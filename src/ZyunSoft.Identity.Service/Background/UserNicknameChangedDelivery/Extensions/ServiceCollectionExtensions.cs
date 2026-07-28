namespace ZyunSoft.Identity.Service.Background.UserNicknameChangedDelivery.Extensions;

internal static class ServiceCollectionExtensions
{
	internal static IServiceCollection AddUserNicknameChangedDeliveryBackgroundService(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);
		_ = services.AddHostedService<UserNicknameChangedDeliveryBackgroundService>();
		return services;
	}
}
