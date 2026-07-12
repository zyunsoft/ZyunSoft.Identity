using Microsoft.Extensions.Configuration;

using Microsoft.Extensions.DependencyInjection;

using ZyunSoft.Identity.Service.Features.AuthFlow.Provider.Discord.Infrastructure.Extensions;

namespace ZyunSoft.Identity.Service.Features.AuthFlow.Provider.Discord.Extensions;

internal static class ServiceCollectionExtensions
{
	internal static IServiceCollection AddDiscordProviderDependencies(this IServiceCollection services, IConfiguration configuration)
	{
		ArgumentNullException.ThrowIfNull(services);
		ArgumentNullException.ThrowIfNull(configuration);
		return services.AddDiscordProviderInfrastructureDependencies(configuration);
	}
}
