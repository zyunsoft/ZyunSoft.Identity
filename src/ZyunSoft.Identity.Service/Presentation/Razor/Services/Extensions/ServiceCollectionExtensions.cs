using ZyunSoft.Identity.Service.Presentation.Razor.Services.SignInMethod.Extensions;

namespace ZyunSoft.Identity.Service.Presentation.Razor.Services.Extensions;

/// <summary>
/// Розширення для реєстрації сервісів presentation-раю.
/// </summary>
internal static class ServiceCollectionExtensions
{
	/// <summary>
	/// Додає сервіси presentation-раю.
	/// </summary>
	internal static IServiceCollection AddPresentationRazorServicesDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		_ = services.AddPresentationRazorServicesAuthDependencies();

		return services;
	}
}
