using Microsoft.Extensions.DependencyInjection;

namespace ZyunSoft.Identity.Service.Features.User.TwoFactorAuthentication.Extensions;

/// <summary>
/// Розширення реєстрації TOTP-залежностей користувача.
/// </summary>
internal static class ServiceCollectionExtensions
{
	/// <summary>
	/// Реєструє сервіс TOTP.
	/// </summary>
	/// <param name="services">Колекція сервісів.</param>
	/// <returns>Оновлена колекція сервісів.</returns>
	internal static IServiceCollection AddUserTotpDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		_ = services.AddSingleton<TotpAuthentication>();
		_ = services.AddScoped<UserTotpAuthentication>();
		return services;
	}
}
