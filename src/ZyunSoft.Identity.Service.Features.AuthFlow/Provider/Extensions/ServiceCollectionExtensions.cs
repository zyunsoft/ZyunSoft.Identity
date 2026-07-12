using Microsoft.Extensions.Configuration;

using Microsoft.Extensions.DependencyInjection;

using ZyunSoft.Identity.Service.Features.AuthFlow.Provider.Discord.Extensions;
using ZyunSoft.Identity.Service.Features.AuthFlow.Provider.Google.Extensions;
using ZyunSoft.Identity.Service.Features.AuthFlow.Provider.Telegram.Extensions;

namespace ZyunSoft.Identity.Service.Features.AuthFlow.Provider.Extensions;

internal static class ServiceCollectionExtensions
{
	internal static IServiceCollection AddProviderDependencies(this IServiceCollection services, IConfiguration configuration)
	{
		ArgumentNullException.ThrowIfNull(services);
		ArgumentNullException.ThrowIfNull(configuration);
		return services
			.AddDiscordProviderDependencies(configuration)
			.AddGoogleProviderDependencies(configuration)
			.AddTelegramProviderDependencies(configuration);
	}
}
