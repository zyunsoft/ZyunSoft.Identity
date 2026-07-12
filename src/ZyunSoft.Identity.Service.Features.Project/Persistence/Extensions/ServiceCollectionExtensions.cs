using Microsoft.Extensions.DependencyInjection;

namespace ZyunSoft.Identity.Service.Features.Project.Persistence.Extensions;

/// <summary>
/// Розширення для реєстрації project-залежностей.
/// </summary>
internal static class ServiceCollectionExtensions
{
	/// <summary>
	/// Додає залежності для проєктів.
	/// </summary>
	/// <param name="services">Колекція сервісів.</param>
	/// <returns>Колекція сервісів.</returns>
	internal static IServiceCollection AddProjectPersistenceDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		_ = services.AddSingleton<ProjectCache>();
		_ = services.AddScoped<ProjectRepository, ProjectPersistence>();

		return services;
	}
}
