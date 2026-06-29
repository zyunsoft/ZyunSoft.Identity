using System.Net;

using ZyunSoft.Identity.Service.Application.Features.Auth.Services;

namespace ZyunSoft.Identity.Service.Infrastructure.Services.Auth.Telegram.Extensions;

/// <summary>
/// Розширення для реєстрації Telegram auth-залежностей.
/// </summary>
internal static class ServiceCollectionExtensions
{
	private const string TelegramHttpClientName = "TelegramAuth";

	/// <summary>
	/// Додає Telegram auth-залежності.
	/// </summary>
	internal static IServiceCollection AddInfrastructureServicesAuthTelegramDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		_ = services.AddHttpContextAccessor();
		_ = services.AddHttpClient(TelegramHttpClientName)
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
