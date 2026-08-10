using Microsoft.AspNetCore.HttpOverrides;

using ZyunSoft.Identity.Service.Http.Authentication.Extensions;
using ZyunSoft.Identity.Service.Http.AuthFlow.Extensions;
using ZyunSoft.Identity.Service.Http.Discord.Extensions;
using ZyunSoft.Identity.Service.Http.SessionUpdates.Extensions;
using ZyunSoft.Identity.Service.Http.Telegram.Extensions;
using ZyunSoft.Identity.Service.Http.Turnstile.Extensions;
using ZyunSoft.Identity.Service.Http.UserAuthorizationRequests.Extensions;

namespace ZyunSoft.Identity.Service.Http.Extensions;

/// <summary>
/// Розширення для реєстрації HTTP-залежностей.
/// </summary>
internal static class ServiceCollectionExtensions
{
	private const string TrustedProxyNetworksKey = "IDENTITY_TRUSTED_PROXY_NETWORKS";

	/// <summary>
	/// Додає HTTP-залежності.
	/// </summary>
	/// <param name="services">Колекція сервісів.</param>
	/// <param name="configuration">Конфігурація застосунку.</param>
	/// <returns>Оновлена колекція сервісів.</returns>
	internal static IServiceCollection AddHttpDependencies(this IServiceCollection services, IConfiguration configuration)
	{
		ArgumentNullException.ThrowIfNull(services);
		ArgumentNullException.ThrowIfNull(configuration);

		_ = services.AddHttpContextAccessor();
		_ = services.Configure<ForwardedHeadersOptions>(options =>
		{
			options.ForwardedHeaders = ForwardedHeaders.XForwardedHost | ForwardedHeaders.XForwardedProto;

			foreach (var network in (configuration[TrustedProxyNetworksKey] ?? string.Empty)
				.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
			{
				options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(network));
			}
		});

		return services
			.AddAuthFlowWebSocketDependencies()
			.AddSessionWebSocketDependencies()
			.AddUserAuthorizationRequestWebSocketDependencies()
			.AddHttpAuthenticationDependencies()
			.AddTelegramDependencies(configuration)
			.AddDiscordDependencies(configuration)
			.AddTurnstileDependencies(configuration);
	}
}
