using ZyunSoft.Identity.Service.Infrastructure.Data.Extensions;
using ZyunSoft.Identity.Service.Infrastructure.Localization.Extensions;
using ZyunSoft.Identity.Service.Infrastructure.Messaging.Extensions;
using ZyunSoft.Identity.Service.Infrastructure.Security.Extensions;
using ZyunSoft.Identity.Service.Infrastructure.Services.Extensions;

namespace ZyunSoft.Identity.Service.Infrastructure.Extensions;

internal static class ServiceCollectionExtensions
{
	internal static IServiceCollection AddInfrastructureDependencies(this IServiceCollection services, IConfiguration configuration)
	{
		return services
			.AddDataDependencies(configuration)
			.AddLocalizationDependencies()
			.AddMessagingDependencies(configuration)
			.AddSecurityDependencies(configuration)
			.AddServicesDependencies(configuration);
	}
}
