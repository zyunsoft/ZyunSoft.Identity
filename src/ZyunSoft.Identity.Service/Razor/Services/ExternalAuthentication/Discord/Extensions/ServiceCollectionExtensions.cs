namespace ZyunSoft.Identity.Service.Razor.Services.ExternalAuthentication.Discord.Extensions;

/// <summary>
/// Реєстрація Discord OAuth-залежностей.
/// </summary>
internal static class ServiceCollectionExtensions
{
	private const string ClientIdKey = "DISCORD_CLIENT_ID";
	private const string ClientSecretKey = "DISCORD_CLIENT_SECRET";

	/// <summary>
	/// Додає Discord OAuth-залежності.
	/// </summary>
	/// <param name="services">Колекція сервісів.</param>
	/// <param name="configuration">Конфігурація застосунку.</param>
	/// <returns>Оновлена колекція сервісів.</returns>
	internal static IServiceCollection AddDiscordExternalAuthenticationDependencies(
		this IServiceCollection services,
		IConfiguration configuration)
	{
		ArgumentNullException.ThrowIfNull(services);
		ArgumentNullException.ThrowIfNull(configuration);

		_ = services.AddOptions<DiscordAuthenticationOptions>()
			.Configure(options =>
			{
				options.ClientId = configuration[ClientIdKey];
				options.ClientSecret = configuration[ClientSecretKey];
			});

		_ = services.AddHttpClient("DiscordExternalAuthentication");
		_ = services.AddSingleton<DiscordExternalAuthenticationProvider>();
		_ = services.AddSingleton<ExternalAuthenticationProvider>(serviceProvider =>
			serviceProvider.GetRequiredService<DiscordExternalAuthenticationProvider>());

		return services;
	}
}
