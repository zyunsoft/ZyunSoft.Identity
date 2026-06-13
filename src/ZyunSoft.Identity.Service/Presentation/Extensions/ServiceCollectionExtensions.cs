using ZyunSoft.Identity.Service.Presentation.Razor.Extensions;

namespace ZyunSoft.Identity.Service.Presentation.Extensions;

/// <summary>
/// Розширення для реєстрації presentation-шару.
/// </summary>
internal static class ServiceCollectionExtensions
{
	/// <summary>
	/// Додає залежності presentation-шару в контейнер.
	/// </summary>
	/// <param name="services">Колекція сервісів.</param>
	/// <returns>Колекція сервісів.</returns>
	internal static IServiceCollection AddPresentationDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		_ = services.AddPresentationRazorDependencies();

		return services;
	}
}
