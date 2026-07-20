using ZyunSoft.Identity.Service.Background.AuthFlowCleanup.Extensions;
using ZyunSoft.Identity.Service.Background.AuthFlowDelivery.Extensions;
using ZyunSoft.Identity.Service.Background.SessionCleanup.Extensions;

namespace ZyunSoft.Identity.Service.Background.Extensions;

internal static class ServiceCollectionExtensions
{
	internal static IServiceCollection AddBackgroundDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		return services
			.AddAuthFlowCleanupBackgroundService()
			.AddAuthFlowDeliveryBackgroundService()
			.AddSessionCleanupBackgroundService();
	}
}
