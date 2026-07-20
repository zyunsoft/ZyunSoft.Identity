using Microsoft.Extensions.DependencyInjection;

namespace ZyunSoft.Identity.Service.Features.User.AccountDeletion.Extensions;

/// <summary>Реєстрація видалення облікового запису користувача.</summary>
internal static class ServiceCollectionExtensions
{
	/// <summary>Додає залежності видалення облікового запису.</summary>
	/// <param name="services">Колекція сервісів.</param>
	/// <returns>Оновлена колекція сервісів.</returns>
	internal static IServiceCollection AddUserAccountDeletionDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		_ = services.AddScoped<UserAccountDeletion>();
		return services;
	}
}
