using Microsoft.Extensions.DependencyInjection;

namespace ZyunSoft.Identity.Service.Workflows.UserProviderManagement.Extensions;

/// <summary>
/// Реєструє workflow керування способами входу користувача.
/// </summary>
internal static class ServiceCollectionExtensions
{
	/// <summary>
	/// Додає workflow керування способами входу користувача.
	/// </summary>
	/// <param name="services">Колекція сервісів.</param>
	/// <returns>Оновлена колекція сервісів.</returns>
	internal static IServiceCollection AddUserProviderManagementWorkflows(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		_ = services.AddScoped<UserProviderManagementWorkflow>();
		return services;
	}
}
