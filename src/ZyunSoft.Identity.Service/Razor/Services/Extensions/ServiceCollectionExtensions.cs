using ZyunSoft.Identity.Service.Razor.Services.ClientIpAddress.Extensions;
using ZyunSoft.Identity.Service.Razor.Services.SignInMethod.Extensions;

namespace ZyunSoft.Identity.Service.Razor.Services.Extensions;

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

		_ = services.AddClientIpAddressDependencies();
		_ = services.AddSignInMethodDependencies();

		return services;
	}
}
