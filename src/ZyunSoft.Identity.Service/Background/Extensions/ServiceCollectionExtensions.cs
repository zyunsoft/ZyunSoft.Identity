using ZyunSoft.Identity.Service.Background.AuthFlowDelivery.Extensions;

namespace ZyunSoft.Identity.Service.Background.Extensions;

internal static class ServiceCollectionExtensions
{
	internal static IServiceCollection AddBackgroundDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		return services.AddAuthFlowDeliveryBackgroundService();
	}
}
