namespace ZyunSoft.Identity.Service.Localization.CurrentLanguage.Extensions;

/// <summary>
/// Розширення для реєстрації поточної мови.
/// </summary>
internal static class ServiceCollectionExtensions
{
	/// <summary>
	/// Додає залежності поточної мови.
	/// </summary>
	/// <param name="services">Колекція сервісів.</param>
	/// <returns>Оновлена колекція сервісів.</returns>
	internal static IServiceCollection AddCurrentLanguageDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		_ = services.AddSingleton<CurrentLanguageContext>();

		return services;
	}
}
