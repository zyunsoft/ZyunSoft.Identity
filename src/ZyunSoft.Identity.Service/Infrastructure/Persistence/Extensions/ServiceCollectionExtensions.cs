using ZyunSoft.Identity.Service.Infrastructure.Persistence.AuthFlows.Extensions;
using ZyunSoft.Identity.Service.Infrastructure.Persistence.Projects.Extensions;
using ZyunSoft.Identity.Service.Infrastructure.Persistence.Sessions.Extensions;
using ZyunSoft.Identity.Service.Infrastructure.Persistence.Users.Extensions;

namespace ZyunSoft.Identity.Service.Infrastructure.Persistence.Extensions;

/// <summary>
/// Розширення для реєстрації persistence-залежностей.
/// </summary>
internal static class ServiceCollectionExtensions
{
	/// <summary>
	/// Додає persistence-рівень залежностей.
	/// </summary>
	/// <param name="services">Колекція сервісів.</param>
	/// <returns>Колекція сервісів.</returns>
	internal static IServiceCollection AddPersistenceDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		_ = services.AddPersistenceAuthFlowsDependencies();
		_ = services.AddPersistenceProjectsDependencies();
		_ = services.AddPersistenceSessionsDependencies();
		_ = services.AddPersistenceUsersDependencies();

		return services;
	}
}
