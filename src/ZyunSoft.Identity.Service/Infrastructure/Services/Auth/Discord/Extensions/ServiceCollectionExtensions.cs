using ZyunSoft.Identity.Service.Application.Features.Auth.Services;

namespace ZyunSoft.Identity.Service.Infrastructure.Services.Auth.Discord.Extensions;

/// <summary>
/// Розширення для реєстрації Discord auth-залежностей.
/// </summary>
internal static class ServiceCollectionExtensions
{
	/// <summary>
	/// Додає Discord auth-залежності.
	/// </summary>
	internal static IServiceCollection AddInfrastructureServicesAuthDiscordDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		_ = services.AddHttpContextAccessor();
		_ = services.AddSingleton<IDiscordAuthService, DiscordAuthService>();

		return services;
	}
}
