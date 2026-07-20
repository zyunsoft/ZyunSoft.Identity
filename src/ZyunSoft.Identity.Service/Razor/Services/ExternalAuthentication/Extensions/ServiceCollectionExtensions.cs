using ZyunSoft.Identity.Service.Razor.Services.ExternalAuthentication.Discord.Extensions;
using ZyunSoft.Identity.Service.Razor.Services.ExternalAuthentication.Google.Extensions;
using ZyunSoft.Identity.Service.Razor.Services.ExternalAuthentication.Telegram.Extensions;

namespace ZyunSoft.Identity.Service.Razor.Services.ExternalAuthentication.Extensions;

/// <summary>
/// Реєстрація сервісів зовнішньої автентифікації.
/// </summary>
internal static class ServiceCollectionExtensions
{
	/// <summary>
	/// Додає залежності зовнішньої автентифікації.
	/// </summary>
	/// <param name="services">Колекція сервісів.</param>
	/// <param name="configuration">Конфігурація застосунку.</param>
	/// <returns>Оновлена колекція сервісів.</returns>
	internal static IServiceCollection AddExternalAuthenticationDependencies(
		this IServiceCollection services,
		IConfiguration configuration)
	{
		ArgumentNullException.ThrowIfNull(services);
		ArgumentNullException.ThrowIfNull(configuration);

		_ = services.AddSingleton<ExternalAuthenticationStateService>();
		_ = services.AddSingleton(serviceProvider => new ExternalAuthenticationProviders(
			serviceProvider.GetServices<ExternalAuthenticationProvider>()));
		_ = services.AddDiscordExternalAuthenticationDependencies(configuration);
		_ = services.AddGoogleExternalAuthenticationDependencies(configuration);
		_ = services.AddTelegramExternalAuthenticationDependencies(configuration);

		return services;
	}
}
