using Microsoft.Extensions.DependencyInjection;

namespace ZyunSoft.Identity.Service.Workflows.ProjectManagement.Extensions;

/// <summary>
/// Розширення реєстрації workflow керування проєктами.
/// </summary>
internal static class ServiceCollectionExtensions
{
	/// <summary>
	/// Реєструє workflow керування проєктами.
	/// </summary>
	/// <param name="services">Колекція сервісів.</param>
	/// <returns>Оновлена колекція сервісів.</returns>
	internal static IServiceCollection AddProjectManagementWorkflows(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		_ = services.AddScoped<ProjectManagementWorkflow>();
		return services;
	}
}
