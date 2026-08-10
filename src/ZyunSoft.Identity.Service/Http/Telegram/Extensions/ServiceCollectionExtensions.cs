using ZyunSoft.Identity.Service.Http.Telegram.Notifications.Extensions;

namespace ZyunSoft.Identity.Service.Http.Telegram.Extensions;

/// <summary>Реєстрація Telegram Bot API.</summary>
internal static class ServiceCollectionExtensions
{
	private const string BotTokenKey = "TELEGRAM_BOT_TOKEN";
	private const string BotUsernameKey = "TELEGRAM_BOT_USERNAME";
	private const string HostKey = "IDENTITY_HOST";
	private const string WebhookUrlKey = "TELEGRAM_WEBHOOK_URL";
	private const string WebhookSecretKey = "TELEGRAM_WEBHOOK_SECRET";

	/// <summary>Додає Telegram-залежності.</summary>
	public static IServiceCollection AddTelegramDependencies(this IServiceCollection services, IConfiguration configuration)
	{
		ArgumentNullException.ThrowIfNull(services);
		ArgumentNullException.ThrowIfNull(configuration);

		var host = configuration[HostKey];
		var publicBaseUrl = string.IsNullOrWhiteSpace(host) ? null : $"https://{host}";

		_ = services.AddSingleton(new TelegramBotOptions
		{
			Token = configuration[BotTokenKey],
			Username = configuration[BotUsernameKey],
			PublicBaseUrl = publicBaseUrl,
			WebhookUrl = configuration[WebhookUrlKey],
			WebhookSecret = configuration[WebhookSecretKey]
		});
		_ = services.AddHttpClient("TelegramBot", client => client.BaseAddress = new Uri("https://api.telegram.org/"));
		_ = services.AddSingleton<TelegramBotClient>();
		_ = services.AddSingleton<TelegramAuthorizationReplyStore>();
		_ = services.AddHostedService<TelegramWebhookRegistrationService>();
		return services.AddTelegramUserNotificationDependencies();
	}
}
