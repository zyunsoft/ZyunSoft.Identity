using ZyunSoft.Identity.Service.Features.AuthFlow.Extensions;
using ZyunSoft.Identity.Service.Features.Project.Extensions;
using ZyunSoft.Identity.Service.Features.Session.Extensions;
using ZyunSoft.Identity.Service.Features.User.Extensions;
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
		return AddFeaturesDependencies(services, configuration)
			.AddPlatformDependencies(configuration)
			.AddPresentationLocalizationDependencies()
			.AddPresentationRazorDependencies(configuration);
	}

	private static IServiceCollection AddFeaturesDependencies(IServiceCollection services, IConfiguration configuration)
	{
		ArgumentNullException.ThrowIfNull(services);
		ArgumentNullException.ThrowIfNull(configuration);

		_ = services.AddAuthFlowDependencies(configuration);
		_ = services.AddSessionDependencies();
		_ = services.AddUserDependencies();
		_ = services.AddProjectDependencies();

		return services;
	}
}
