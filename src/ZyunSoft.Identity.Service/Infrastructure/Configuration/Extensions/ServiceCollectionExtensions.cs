using ZyunSoft.Identity.Service.Infrastructure.Configuration.Authentication.Extensions;
using ZyunSoft.Identity.Service.Infrastructure.Configuration.Discord.Extensions;
using ZyunSoft.Identity.Service.Infrastructure.Configuration.Google.Extensions;
using ZyunSoft.Identity.Service.Infrastructure.Configuration.Telegram.Extensions;

namespace ZyunSoft.Identity.Service.Infrastructure.Configuration.Extensions;

/// <summary>
/// Розширення для реєстрації configuration-залежностей.
/// </summary>
internal static class ServiceCollectionExtensions
{
	/// <summary>
	/// Додає configuration-залежності.
	/// </summary>
	/// <param name="services">Колекція сервісів.</param>
	/// <param name="configuration">Конфігурація застосунку.</param>
	/// <returns>Колекція сервісів.</returns>
	internal static IServiceCollection AddConfigurationDependencies(
		this IServiceCollection services,
		IConfiguration configuration)
	{
		ArgumentNullException.ThrowIfNull(services);
		ArgumentNullException.ThrowIfNull(configuration);

		return services
			.AddAuthenticationConfigurationDependencies(configuration)
			.AddDiscordConfigurationDependencies(configuration)
			.AddGoogleConfigurationDependencies(configuration)
			.AddTelegramConfigurationDependencies(configuration);
	}
}
