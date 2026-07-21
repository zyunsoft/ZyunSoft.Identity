using Microsoft.Extensions.DependencyInjection;

namespace ZyunSoft.Identity.Service.Workflows.SessionManagement.Extensions;

/// <summary>
/// Розширення реєстрації workflow керування сесіями.
/// </summary>
internal static class ServiceCollectionExtensions
{
	/// <summary>
	/// Реєструє workflow керування сесіями.
	/// </summary>
	/// <param name="services">Колекція сервісів.</param>
	/// <returns>Оновлена колекція сервісів.</returns>
	internal static IServiceCollection AddSessionManagementWorkflows(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		_ = services.AddScoped<CreateSessionWorkflow>();
		_ = services.AddScoped<SessionManagementWorkflow>();
		_ = services.AddScoped<ProcessSessionTerminationDeliveryWorkflow>();
		return services;
	}
}
