using ZyunSoft.Identity.Service.Presentation.Http.Services.ClientIpAddress.Extensions;

namespace ZyunSoft.Identity.Service.Presentation.Http.Services.Extensions;

/// <summary>
/// Розширення для реєстрації presentation-HTTP сервісів.
/// </summary>
internal static class ServiceCollectionExtensions
{
	/// <summary>
	/// Додає presentation-HTTP сервіси в контейнер.
	/// </summary>
	/// <param name="services">Колекція сервісів.</param>
	/// <returns>Колекція сервісів.</returns>
	internal static IServiceCollection AddPresentationHttpServicesDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		_ = services.AddClientIpAddressDependencies();

		return services;
	}
}
