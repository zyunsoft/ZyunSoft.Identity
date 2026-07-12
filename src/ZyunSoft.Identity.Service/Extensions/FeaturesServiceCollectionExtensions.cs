using ZyunSoft.Identity.Service.Features.AuthFlow.Extensions;
using ZyunSoft.Identity.Service.Features.Project.Extensions;
using ZyunSoft.Identity.Service.Features.Session.Extensions;
using ZyunSoft.Identity.Service.Features.User.Extensions;

namespace ZyunSoft.Identity.Service.Extensions;

/// <summary>
/// Розширення для реєстрації feature-сервісів application-шару.
/// </summary>
internal static class FeaturesServiceCollectionExtensions
{
	/// <summary>
	/// Додає feature-сервіси application-шару в контейнер.
	/// </summary>
	/// <param name="services">Колекція сервісів.</param>
	/// <param name="configuration">Конфігурація застосунку.</param>
	/// <returns>Колекція сервісів.</returns>
	internal static IServiceCollection AddFeaturesDependencies(this IServiceCollection services, IConfiguration configuration)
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
