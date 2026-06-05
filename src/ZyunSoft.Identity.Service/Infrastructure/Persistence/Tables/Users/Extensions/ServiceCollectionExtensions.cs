using ZyunSoft.Identity.Service.Domain.User;

namespace ZyunSoft.Identity.Service.Infrastructure.Persistence.Tables.Users.Extensions;

/// <summary>
/// Розширення для реєстрації user-залежностей.
/// </summary>
internal static class ServiceCollectionExtensions
{
	/// <summary>
	/// Додає залежності для користувачів.
	/// </summary>
	/// <param name="services">Колекція сервісів.</param>
	/// <returns>Колекція сервісів.</returns>
	internal static IServiceCollection AddPersistenceTablesUsersDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		_ = services.AddSingleton<UserCache>();
		_ = services.AddScoped<UserRepository, UserPersistence>();

		return services;
	}
}
