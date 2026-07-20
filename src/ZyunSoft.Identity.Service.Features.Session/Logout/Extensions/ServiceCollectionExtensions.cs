using Microsoft.Extensions.DependencyInjection;

namespace ZyunSoft.Identity.Service.Features.Session.Logout.Extensions;

/// <summary>
/// Реєстрація use case завершення сесії.
/// </summary>
internal static class ServiceCollectionExtensions
{
	/// <summary>
	/// Додає залежності завершення сесії.
	/// </summary>
	/// <param name="services">Колекція сервісів.</param>
	/// <returns>Оновлена колекція сервісів.</returns>
	internal static IServiceCollection AddSessionLogoutDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		_ = services.AddScoped<LogoutSession>();

		return services;
	}
}
