namespace ZyunSoft.Identity.Service.Presentation.Razor.Services.SignInMethod.Extensions;

/// <summary>
/// Розширення для реєстрації auth-сервісів presentation-раю.
/// </summary>
internal static class ServiceCollectionExtensions
{
	/// <summary>
	/// Додає auth-сервіси presentation-раю.
	/// </summary>
	internal static IServiceCollection AddPresentationRazorServicesAuthDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		_ = services.AddSingleton<SignInMethodService>();

		return services;
	}
}
