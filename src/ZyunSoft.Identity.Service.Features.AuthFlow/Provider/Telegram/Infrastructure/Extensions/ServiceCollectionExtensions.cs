using System.Net;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using ZyunSoft.Identity.Service.Platform.Configuration.Extensions;

namespace ZyunSoft.Identity.Service.Features.AuthFlow.Provider.Telegram.Infrastructure.Extensions;

internal static class ServiceCollectionExtensions
{
	private const string ClientIdKey = "TELEGRAM_CLIENT_ID";
	private const string ClientSecretKey = "TELEGRAM_CLIENT_SECRET";
	private const string BotTokenKey = "TELEGRAM_BOT_TOKEN";
	private const string BotUsernameKey = "TELEGRAM_BOT_USERNAME";
	private const string HttpClientName = "TelegramAuth";

	internal static IServiceCollection AddTelegramProviderInfrastructureDependencies(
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

		_ = services.AddHttpContextAccessor();
		_ = services.AddHttpClient(HttpClientName)
			.ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
			{
				AutomaticDecompression = DecompressionMethods.GZip
					| DecompressionMethods.Deflate
					| DecompressionMethods.Brotli
			});
		_ = services.AddSingleton<ITelegramAuthService, TelegramAuthService>();

		return services;
	}
}
