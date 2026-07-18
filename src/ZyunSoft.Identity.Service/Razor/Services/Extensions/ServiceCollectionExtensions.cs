using ZyunSoft.Identity.Service.Razor.Services.ClientIpAddress.Extensions;

namespace ZyunSoft.Identity.Service.Razor.Services.Extensions;

/// <summary>
/// Розширення для реєстрації Razor-сервісів.
/// </summary>
internal static class ServiceCollectionExtensions
{
	/// <summary>
	/// Додає Razor-сервіси.
	/// </summary>
	internal static IServiceCollection AddRazorServicesDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		_ = services.AddClientIpAddressDependencies();

		return services;
	}
}
