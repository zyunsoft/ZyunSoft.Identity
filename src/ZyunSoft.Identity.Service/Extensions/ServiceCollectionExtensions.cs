using ZyunSoft.Identity.Service.Localization.Extensions;
using ZyunSoft.Identity.Service.Platform.Extensions;
using ZyunSoft.Identity.Service.Razor.Extensions;

namespace ZyunSoft.Identity.Service.Extensions;

/// <summary>
/// Розширення для реєстрації залежностей сервісу ідентифікації.
/// </summary>
public static class ServiceCollectionExtensions
{
	/// <summary>
	/// Реєструє залежності сервісу ідентифікації.
	/// </summary>
	/// <param name="services">Колекція сервісів застосунку.</param>
	/// <param name="configuration">Конфігурація застосунку.</param>
	/// <returns>Оновлена колекція сервісів.</returns>
	public static IServiceCollection AddIdentityServiceDependencies(this IServiceCollection services, IConfiguration configuration)
	{
		return services
			.AddFeaturesDependencies(configuration)
			.AddPlatformDependencies(configuration)
			.AddPresentationLocalizationDependencies()
			.AddPresentationRazorDependencies(configuration);
	}
}
