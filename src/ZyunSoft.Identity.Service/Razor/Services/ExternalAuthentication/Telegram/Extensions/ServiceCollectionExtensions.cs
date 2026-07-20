namespace ZyunSoft.Identity.Service.Razor.Services.ExternalAuthentication.Telegram.Extensions;

/// <summary>
/// Реєстрація Telegram OAuth-залежностей.
/// </summary>
internal static class ServiceCollectionExtensions
{
	private const string ClientIdKey = "TELEGRAM_CLIENT_ID";
	private const string ClientSecretKey = "TELEGRAM_CLIENT_SECRET";

	/// <summary>
	/// Додає Telegram OAuth-залежності.
	/// </summary>
	/// <param name="services">Колекція сервісів.</param>
	/// <param name="configuration">Конфігурація застосунку.</param>
	/// <returns>Оновлена колекція сервісів.</returns>
	internal static IServiceCollection AddTelegramExternalAuthenticationDependencies(
		this IServiceCollection services,
		IConfiguration configuration)
	{
		ArgumentNullException.ThrowIfNull(services);
		ArgumentNullException.ThrowIfNull(configuration);

		_ = services.AddOptions<TelegramAuthenticationOptions>()
			.Configure(options =>
			{
				options.ClientId = configuration[ClientIdKey];
				options.ClientSecret = configuration[ClientSecretKey];
			});

		_ = services.AddHttpClient("TelegramExternalAuthentication")
			.ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
			{
				AutomaticDecompression = System.Net.DecompressionMethods.GZip
					| System.Net.DecompressionMethods.Deflate
					| System.Net.DecompressionMethods.Brotli
			});
		_ = services.AddSingleton<TelegramExternalAuthenticationProvider>();
		_ = services.AddSingleton<ExternalAuthenticationProvider>(serviceProvider =>
			serviceProvider.GetRequiredService<TelegramExternalAuthenticationProvider>());

		return services;
	}
}
