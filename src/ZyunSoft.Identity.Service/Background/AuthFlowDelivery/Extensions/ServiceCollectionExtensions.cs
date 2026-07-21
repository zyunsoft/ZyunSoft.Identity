namespace ZyunSoft.Identity.Service.Background.AuthFlowDelivery.Extensions;

internal static class ServiceCollectionExtensions
{
	internal static IServiceCollection AddAuthFlowDeliveryBackgroundService(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		_ = services.AddHostedService<AuthFlowDeliveryBackgroundService>();
		return services;
	}
}
