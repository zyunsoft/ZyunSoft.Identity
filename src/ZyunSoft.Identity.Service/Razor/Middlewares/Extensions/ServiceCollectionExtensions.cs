using ZyunSoft.Identity.Service.Razor.Middlewares.Authentication.Extensions;

namespace ZyunSoft.Identity.Service.Razor.Middlewares.Extensions;

/// <summary>
/// Розширення для підключення middleware presentation-шару.
/// </summary>
internal static class ServiceCollectionExtensions
{
	/// <summary>
	/// Реєструє всі middleware presentation-шару.
	/// </summary>
	/// <param name="services">Колекція сервісів.</param>
	/// <returns>Колекція сервісів.</returns>
	internal static IServiceCollection AddRazorMiddlewaresDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		_ = services.AddRazorAuthenticationDependencies();

		return services;
	}
}
