using ZyunSoft.Identity.Service.Infrastructure.Cache.Extensions;
using ZyunSoft.Identity.Service.Infrastructure.Data.Extensions;
using ZyunSoft.Identity.Service.Infrastructure.Localization.Extensions;
using ZyunSoft.Identity.Service.Infrastructure.Messaging.Extensions;
using ZyunSoft.Identity.Service.Infrastructure.Security.Extensions;

namespace ZyunSoft.Identity.Service.Infrastructure.Extensions;

internal static class ServiceCollectionExtensions
{
	internal static IServiceCollection AddInfrastructureDependencies(this IServiceCollection services, IConfiguration configuration)
	{
		return services
			.AddDataDependencies(configuration)
			.AddMessagingDependencies(configuration)
			.AddCacheDependencies(configuration)
			.AddLocalizationDependencies()
			.AddSecurityDependencies(configuration);
	}
}
