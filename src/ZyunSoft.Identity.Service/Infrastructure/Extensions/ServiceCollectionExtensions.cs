using ZyunSoft.Identity.Service.Infrastructure.Localization;
using ZyunSoft.Identity.Service.Infrastructure.Security;

namespace ZyunSoft.Identity.Service.Infrastructure.Extensions;

internal static class ServiceCollectionExtensions
{
	internal static IServiceCollection AddInfrastructureDependencies(this IServiceCollection services, IConfiguration configuration)
	{
		return services
			.AddLocalizationDependencies()
			.AddSecurityDependencies(configuration);
	}
}
