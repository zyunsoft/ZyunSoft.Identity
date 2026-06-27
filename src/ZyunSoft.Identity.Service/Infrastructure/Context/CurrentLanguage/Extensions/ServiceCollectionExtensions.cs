using ZyunSoft.Identity.Service.Application.Context;

namespace ZyunSoft.Identity.Service.Infrastructure.Context.CurrentLanguage.Extensions;

/// <summary>
/// Розширення для реєстрації контексту поточної мови.
/// </summary>
internal static class ServiceCollectionExtensions
{
	/// <summary>
	/// Додає контекст поточної мови в контейнер.
	/// </summary>
	/// <param name="services">Колекція сервісів.</param>
	/// <returns>Колекція сервісів.</returns>
	internal static IServiceCollection AddInfrastructureContextCurrentLanguageDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		_ = services.AddSingleton<ICurrentLanguageContext, CurrentLanguageContext>();

		return services;
	}
}
