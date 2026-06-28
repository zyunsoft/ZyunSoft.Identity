using ZyunSoft.Identity.Service.Application.Features.Auth.Services;

namespace ZyunSoft.Identity.Service.Infrastructure.Services.Auth.Telegram.Extensions;

/// <summary>
/// Розширення для реєстрації Telegram auth-залежностей.
/// </summary>
internal static class ServiceCollectionExtensions
{
	/// <summary>
	/// Додає Telegram auth-залежності.
	/// </summary>
	internal static IServiceCollection AddInfrastructureServicesAuthTelegramDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		_ = services.AddHttpContextAccessor();
		_ = services.AddSingleton<ITelegramAuthService, TelegramAuthService>();

		return services;
	}
}
