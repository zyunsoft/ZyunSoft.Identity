using ZyunSoft.Identity.Service.Application.Features.Extensions;

namespace ZyunSoft.Identity.Service.Application.Extensions;

internal static class ServiceCollectionExtensions
{
	internal static IServiceCollection AddApplicationDependencies(this IServiceCollection services)
	{
		return services.AddApplicationFeaturesDependencies();
	}
}
