using ZyunSoft.Identity.Service.Domain.Session;

namespace ZyunSoft.Identity.Service.Infrastructure.Persistence.Tables.Sessions.Extensions;

/// <summary>
/// Розширення для реєстрації session-залежностей.
/// </summary>
internal static class ServiceCollectionExtensions
{
	/// <summary>
	/// Додає залежності для сесій.
	/// </summary>
	/// <param name="services">Колекція сервісів.</param>
	/// <returns>Колекція сервісів.</returns>
	internal static IServiceCollection AddPersistenceTablesSessionsDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		_ = services.AddSingleton<SessionCache>();
		_ = services.AddScoped<SessionRepository, SessionPersistence>();

		return services;
	}
}
