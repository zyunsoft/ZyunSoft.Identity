using ZyunSoft.Identity.Service.Infrastructure.Data.Tables.AuthFlows.Extensions;
using ZyunSoft.Identity.Service.Infrastructure.Data.Tables.Projects.Extensions;
using ZyunSoft.Identity.Service.Infrastructure.Data.Tables.Sessions.Extensions;
using ZyunSoft.Identity.Service.Infrastructure.Data.Tables.Users.Extensions;

namespace ZyunSoft.Identity.Service.Infrastructure.Data.Tables.Extensions;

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
	internal static IServiceCollection AddDataTablesDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		_ = services.AddDataTablesAuthFlowsDependencies();
		_ = services.AddDataTablesProjectsDependencies();
		_ = services.AddDataTablesSessionsDependencies();
		_ = services.AddDataTablesUsersDependencies();

		return services;
	}
}
