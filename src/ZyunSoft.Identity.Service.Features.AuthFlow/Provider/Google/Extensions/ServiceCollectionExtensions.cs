using Microsoft.Extensions.Configuration;

using Microsoft.Extensions.DependencyInjection;

using ZyunSoft.Identity.Service.Features.AuthFlow.Provider.Google.Infrastructure.Extensions;

namespace ZyunSoft.Identity.Service.Features.AuthFlow.Provider.Google.Extensions;

internal static class ServiceCollectionExtensions
{
	internal static IServiceCollection AddGoogleProviderDependencies(this IServiceCollection services, IConfiguration configuration)
	{
		ArgumentNullException.ThrowIfNull(services);
		ArgumentNullException.ThrowIfNull(configuration);
		return services.AddGoogleProviderInfrastructureDependencies(configuration);
	}
}
