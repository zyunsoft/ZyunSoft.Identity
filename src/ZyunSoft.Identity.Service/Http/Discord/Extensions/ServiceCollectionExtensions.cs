using ZyunSoft.Identity.Service.Http.Discord.Notifications;
using ZyunSoft.Identity.Service.Workflows.UserNotifications;

namespace ZyunSoft.Identity.Service.Http.Discord.Extensions;

internal static class ServiceCollectionExtensions
{
	private const string TokenKey = "DISCORD_BOT_TOKEN";
	private const string ClientIdKey = "DISCORD_CLIENT_ID";
	private const string PublicKeyKey = "DISCORD_PUBLIC_KEY";
	private const string HostKey = "IDENTITY_HOST";

	internal static IServiceCollection AddDiscordDependencies(this IServiceCollection services, IConfiguration configuration)
	{
		var host = configuration[HostKey];
		_ = services.AddSingleton(new DiscordBotOptions
		{
			Token = configuration[TokenKey],
			ApplicationId = configuration[ClientIdKey],
			PublicKey = configuration[PublicKeyKey],
			PublicBaseUrl = string.IsNullOrWhiteSpace(host) ? null : $"https://{host}"
		});
		_ = services.AddHttpClient("DiscordBot", client => client.BaseAddress = new Uri("https://discord.com/api/v10/"));
		_ = services.AddSingleton<DiscordBotClient>();
		_ = services.AddSingleton<DiscordAuthorizationTotpStore>();
		_ = services.AddHostedService<DiscordBotCommandRegistrationService>();
		_ = services.AddScoped<UserNotificationSender, DiscordUserNotificationSender>();
		return services;
	}
}
