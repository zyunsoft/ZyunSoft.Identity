
using ZyunSoft.Identity.Service.Infrastructure.Configuration.Extensions;

namespace ZyunSoft.Identity.Service.Infrastructure.Configuration.Telegram.Extensions;
/// <summary>
/// Розширення для реєстрації telegram configuration-залежностей.
/// </summary>
internal static class ServiceCollectionExtensions
{
	private const string ClientIdKey = "TELEGRAM_CLIENT_ID";
	private const string ClientSecretKey = "TELEGRAM_CLIENT_SECRET";
	private const string BotTokenKey = "TELEGRAM_BOT_TOKEN";
	private const string BotUsernameKey = "TELEGRAM_BOT_USERNAME";

	/// <summary>
	/// Додає telegram configuration-залежності.
	/// </summary>
	/// <param name="services">Колекція сервісів.</param>
	/// <param name="configuration">Конфігурація застосунку.</param>
	/// <returns>Колекція сервісів.</returns>
	internal static IServiceCollection AddTelegramConfigurationDependencies(
		this IServiceCollection services,
		IConfiguration configuration)
	{
		ArgumentNullException.ThrowIfNull(services);
		ArgumentNullException.ThrowIfNull(configuration);

		_ = services.AddOptions<TelegramEnvironmentOptions>()
				.Configure(options =>
				{
					options.ClientId = configuration.GetRequiredString(ClientIdKey);
					options.ClientSecret = configuration.GetRequiredString(ClientSecretKey);
					options.BotToken = configuration[BotTokenKey] ?? string.Empty;
					options.BotUsername = configuration[BotUsernameKey] ?? string.Empty;
				})
				.Validate(options => !string.IsNullOrWhiteSpace(options.ClientId))
				.Validate(options => !string.IsNullOrWhiteSpace(options.ClientSecret))
				.ValidateOnStart();

		return services;
	}
}
