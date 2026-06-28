using ZyunSoft.Identity.Service.Infrastructure.Services.Auth.Discord.Extensions;
using ZyunSoft.Identity.Service.Infrastructure.Services.Auth.Google.Extensions;
using ZyunSoft.Identity.Service.Infrastructure.Services.Auth.Telegram.Extensions;

namespace ZyunSoft.Identity.Service.Infrastructure.Services.Auth.Extensions;

/// <summary>
/// Розширення для реєстрації auth-сервісів інфраструктурного шару.
/// </summary>
internal static class ServiceCollectionExtensions
{
	/// <summary>
	/// Додає auth-сервіси.
	/// </summary>
	internal static IServiceCollection AddInfrastructureServicesAuthDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		_ = services.AddInfrastructureServicesAuthDiscordDependencies();
		_ = services.AddInfrastructureServicesAuthTelegramDependencies();
		_ = services.AddInfrastructureServicesAuthGoogleDependencies();

		return services;
	}
}
