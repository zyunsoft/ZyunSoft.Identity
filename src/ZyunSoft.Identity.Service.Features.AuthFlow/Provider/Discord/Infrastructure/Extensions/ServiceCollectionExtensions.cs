using Microsoft.Extensions.Configuration;

using Microsoft.Extensions.DependencyInjection;

using ZyunSoft.Identity.Service.Platform.Configuration.Extensions;

namespace ZyunSoft.Identity.Service.Features.AuthFlow.Provider.Discord.Infrastructure.Extensions;

internal static class ServiceCollectionExtensions
{
	private const string ClientIdKey = "DISCORD_CLIENT_ID";
	private const string ClientSecretKey = "DISCORD_CLIENT_SECRET";

	internal static IServiceCollection AddDiscordProviderInfrastructureDependencies(
		this IServiceCollection services,
		IConfiguration configuration)
	{
		ArgumentNullException.ThrowIfNull(services);
		ArgumentNullException.ThrowIfNull(configuration);

		_ = services.AddOptions<DiscordEnvironmentOptions>()
			.Configure(options =>
			{
				options.ClientId = configuration.GetRequiredString(ClientIdKey);
				options.ClientSecret = configuration.GetRequiredString(ClientSecretKey);
			})
			.Validate(options => !string.IsNullOrWhiteSpace(options.ClientId))
			.Validate(options => !string.IsNullOrWhiteSpace(options.ClientSecret))
			.ValidateOnStart();

		_ = services.AddHttpContextAccessor();
		_ = services.AddSingleton<IDiscordAuthService, DiscordAuthService>();

		return services;
	}
}
