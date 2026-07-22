using ZyunSoft.Identity.Service.Razor.Services.AuthFlow.Extensions;
using ZyunSoft.Identity.Service.Razor.Services.ClientIpAddress.Extensions;
using ZyunSoft.Identity.Service.Razor.Services.ExternalAuthentication.Extensions;
using ZyunSoft.Identity.Service.Razor.Services.ProjectApiTest.Extensions;
using ZyunSoft.Identity.Service.Razor.Services.ProjectAuthenticationTest.Extensions;

namespace ZyunSoft.Identity.Service.Razor.Services.Extensions;

/// <summary>
/// Розширення для реєстрації Razor-сервісів.
/// </summary>
internal static class ServiceCollectionExtensions
{
	/// <summary>
	/// Додає Razor-сервіси.
	/// </summary>
	/// <param name="services">Колекція сервісів.</param>
	/// <param name="configuration">Конфігурація застосунку.</param>
	/// <returns>Оновлена колекція сервісів.</returns>
	internal static IServiceCollection AddRazorServicesDependencies(
		this IServiceCollection services,
		IConfiguration configuration)
	{
		ArgumentNullException.ThrowIfNull(services);
		ArgumentNullException.ThrowIfNull(configuration);

		_ = services.AddAuthFlowBrowserContextDependencies();
		_ = services.AddClientIpAddressDependencies();
		_ = services.AddExternalAuthenticationDependencies(configuration);
		_ = services.AddProjectAuthenticationTestContextDependencies();
		_ = services.AddProjectApiTestDependencies();

		return services;
	}
}
