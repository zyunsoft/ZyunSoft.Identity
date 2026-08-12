using ZyunSoft.Identity.Service.Workflows.ProjectDelivery;

namespace ZyunSoft.Identity.Service.Background.ProjectDelivery.Extensions;

internal static class ServiceCollectionExtensions
{
	internal static IServiceCollection AddProjectDeliveryDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		_ = services.AddHttpClient("ProjectDeliveryCallback");
		_ = services.AddScoped<ProjectDeliveryDispatcher, ConfiguredProjectDeliveryDispatcher>();
		return services;
	}
}
