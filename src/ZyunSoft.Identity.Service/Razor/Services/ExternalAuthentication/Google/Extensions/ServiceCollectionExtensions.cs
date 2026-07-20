namespace ZyunSoft.Identity.Service.Razor.Services.ExternalAuthentication.Google.Extensions;

/// <summary>
/// Реєстрація Google OpenID Connect-залежностей.
/// </summary>
internal static class ServiceCollectionExtensions
{
	private const string ClientIdKey = "GOOGLE_CLIENT_ID";
	private const string ClientSecretKey = "GOOGLE_CLIENT_SECRET";

	/// <summary>
	/// Додає Google OpenID Connect-залежності.
	/// </summary>
	/// <param name="services">Колекція сервісів.</param>
	/// <param name="configuration">Конфігурація застосунку.</param>
	/// <returns>Оновлена колекція сервісів.</returns>
	internal static IServiceCollection AddGoogleExternalAuthenticationDependencies(
		this IServiceCollection services,
		IConfiguration configuration)
	{
		ArgumentNullException.ThrowIfNull(services);
		ArgumentNullException.ThrowIfNull(configuration);

		_ = services.AddOptions<GoogleAuthenticationOptions>()
			.Configure(options =>
			{
				options.ClientId = configuration[ClientIdKey];
				options.ClientSecret = configuration[ClientSecretKey];
			});

		_ = services.AddHttpClient("GoogleExternalAuthentication");
		_ = services.AddSingleton<GoogleExternalAuthenticationProvider>();
		_ = services.AddSingleton<ExternalAuthenticationProvider>(serviceProvider =>
			serviceProvider.GetRequiredService<GoogleExternalAuthenticationProvider>());

		return services;
	}
}
