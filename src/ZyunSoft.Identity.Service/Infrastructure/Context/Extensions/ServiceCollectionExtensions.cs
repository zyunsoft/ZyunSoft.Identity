using ZyunSoft.Identity.Service.Infrastructure.Context.CurrentLanguage.Extensions;

namespace ZyunSoft.Identity.Service.Infrastructure.Context.Extensions;

/// <summary>
/// Розширення для реєстрації контекстів інфраструктурного шару.
/// </summary>
internal static class ServiceCollectionExtensions
{
	/// <summary>
	/// Додає контексти інфраструктурного шару в контейнер.
	/// </summary>
	/// <param name="services">Колекція сервісів.</param>
	/// <returns>Колекція сервісів.</returns>
	internal static IServiceCollection AddContextDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		_ = services.AddInfrastructureContextCurrentLanguageDependencies();

		return services;
	}
}
