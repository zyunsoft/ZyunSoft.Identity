using ZyunSoft.Identity.ApiClient.Extensions;
using ZyunSoft.Identity.Service.Background.Extensions;
using ZyunSoft.Identity.Service.Http.Extensions;
using ZyunSoft.Identity.Service.Localization.Extensions;
using ZyunSoft.Identity.Service.Platform.Extensions;
using ZyunSoft.Identity.Service.Razor.Extensions;
using ZyunSoft.Identity.Service.SharedKernel.Extensions;
using ZyunSoft.Identity.Service.Workflows.Extensions;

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
			.AddZyunSoftIdentityClientFactory()
			.AddPlatformDependencies(configuration)
			.AddSharedKernelDependencies()
			.AddWorkflowsDependencies()
			.AddBackgroundDependencies()
			.AddLocalizationDependencies()
			.AddHttpDependencies(configuration)
			.AddRazorDependencies(configuration);
	}
}
