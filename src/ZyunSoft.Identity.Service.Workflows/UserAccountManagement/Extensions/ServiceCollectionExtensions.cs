using Microsoft.Extensions.DependencyInjection;

namespace ZyunSoft.Identity.Service.Workflows.UserAccountManagement.Extensions;

/// <summary>Реєстрація workflow видалення облікового запису.</summary>
internal static class ServiceCollectionExtensions
{
	/// <summary>Додає workflow видалення облікового запису.</summary>
	/// <param name="services">Колекція сервісів.</param>
	/// <returns>Оновлена колекція сервісів.</returns>
	internal static IServiceCollection AddUserAccountManagementWorkflows(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		_ = services.AddScoped<DeleteUserAccountWorkflow>();
		return services;
	}
}
