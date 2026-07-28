using Microsoft.Extensions.DependencyInjection;

using ZyunSoft.Identity.Service.Features.Session.Delivery.Extensions;
using ZyunSoft.Identity.Service.Features.Session.Logout.Extensions;
using ZyunSoft.Identity.Service.Features.Session.Persistence.Extensions;
using ZyunSoft.Identity.Service.Features.Session.ProjectAccess.Extensions;
using ZyunSoft.Identity.Service.Features.Session.Renewal.Extensions;

namespace ZyunSoft.Identity.Service.Features.Session.Extensions;

/// <summary>Розширення реєстрації feature Session.</summary>
public static class ServiceCollectionExtensions
{
	/// <summary>Реєструє залежності feature Session.</summary>
	/// <param name="services">Колекція сервісів.</param>
	/// <returns>Оновлена колекція сервісів.</returns>
	public static IServiceCollection AddSessionFeatureDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		return services
			.AddUserProjectAccessDependencies()
			.AddSessionTerminationDeliveryDependencies()
			.AddSessionPersistenceDependencies()
			.AddSessionLogoutDependencies()
			.AddSessionRenewalDependencies();
	}
}
