using Microsoft.Extensions.Configuration;

using Microsoft.Extensions.DependencyInjection;

using ZyunSoft.Identity.Service.Features.AuthFlow.Persistence.Extensions;
using ZyunSoft.Identity.Service.Features.AuthFlow.Provider.Extensions;

namespace ZyunSoft.Identity.Service.Features.AuthFlow.Extensions;

internal static class ServiceCollectionExtensions
{
	internal static IServiceCollection AddAuthFlowDependencies(this IServiceCollection services, IConfiguration configuration)
	{
		ArgumentNullException.ThrowIfNull(services);
		ArgumentNullException.ThrowIfNull(configuration);
		return services
			.AddAuthFlowPersistenceDependencies()
			.AddProviderDependencies(configuration);
	}
}
