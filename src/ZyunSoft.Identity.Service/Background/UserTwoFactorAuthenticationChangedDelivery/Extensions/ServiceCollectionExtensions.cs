namespace ZyunSoft.Identity.Service.Background.UserTwoFactorAuthenticationChangedDelivery.Extensions;

internal static class ServiceCollectionExtensions
{
	internal static IServiceCollection AddUserTwoFactorAuthenticationChangedDeliveryBackgroundService(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);
		_ = services.AddHostedService<UserTwoFactorAuthenticationChangedDeliveryBackgroundService>();
		return services;
	}
}
