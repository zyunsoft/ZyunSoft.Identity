
using ZyunSoft.Identity.Service.Infrastructure.Configuration.Extensions;

namespace ZyunSoft.Identity.Service.Infrastructure.Configuration.Discord.Extensions;
/// <summary>
/// Розширення для реєстрації discord configuration-залежностей.
/// </summary>
internal static class ServiceCollectionExtensions
{
	private const string ClientIdKey = "DISCORD_CLIENT_ID";
	private const string ClientSecretKey = "DISCORD_CLIENT_SECRET";

	/// <summary>
	/// Додає discord configuration-залежності.
	/// </summary>
	/// <param name="services">Колекція сервісів.</param>
	/// <param name="configuration">Конфігурація застосунку.</param>
	/// <returns>Колекція сервісів.</returns>
	internal static IServiceCollection AddDiscordConfigurationDependencies(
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

		return services;
	}
}
