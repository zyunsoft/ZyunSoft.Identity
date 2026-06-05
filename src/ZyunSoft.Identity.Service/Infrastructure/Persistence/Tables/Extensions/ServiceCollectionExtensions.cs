using ZyunSoft.Identity.Service.Infrastructure.Persistence.Tables.AuthFlows.Extensions;
using ZyunSoft.Identity.Service.Infrastructure.Persistence.Tables.Projects.Extensions;
using ZyunSoft.Identity.Service.Infrastructure.Persistence.Tables.Sessions.Extensions;
using ZyunSoft.Identity.Service.Infrastructure.Persistence.Tables.Users.Extensions;

namespace ZyunSoft.Identity.Service.Infrastructure.Persistence.Tables.Extensions;

/// <summary>
/// Розширення для реєстрації table-залежностей.
/// </summary>
internal static class ServiceCollectionExtensions
{
	/// <summary>
	/// Додає table-рівень залежностей.
	/// </summary>
	/// <param name="services">Колекція сервісів.</param>
	/// <returns>Колекція сервісів.</returns>
	internal static IServiceCollection AddPersistenceTablesDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		_ = services.AddPersistenceTablesAuthFlowsDependencies();
		_ = services.AddPersistenceTablesProjectsDependencies();
		_ = services.AddPersistenceTablesSessionsDependencies();
		_ = services.AddPersistenceTablesUsersDependencies();

		return services;
	}
}
