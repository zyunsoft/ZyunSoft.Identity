using Microsoft.Extensions.Configuration;

using Microsoft.Extensions.DependencyInjection;

using ZyunSoft.Identity.Service.Features.AuthFlow.Provider.Telegram.Infrastructure.Extensions;

namespace ZyunSoft.Identity.Service.Features.AuthFlow.Provider.Telegram.Extensions;

internal static class ServiceCollectionExtensions
{
	internal static IServiceCollection AddTelegramProviderDependencies(this IServiceCollection services, IConfiguration configuration)
	{
		ArgumentNullException.ThrowIfNull(services);
		ArgumentNullException.ThrowIfNull(configuration);
		return services.AddTelegramProviderInfrastructureDependencies(configuration);
	}
}
