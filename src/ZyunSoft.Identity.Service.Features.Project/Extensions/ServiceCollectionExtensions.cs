using Microsoft.Extensions.DependencyInjection;

using ZyunSoft.Identity.Service.Features.Project.Persistence.Extensions;

namespace ZyunSoft.Identity.Service.Features.Project.Extensions;

/// <summary>Розширення реєстрації feature Project.</summary>
public static class ServiceCollectionExtensions
{
	/// <summary>Реєструє залежності feature Project.</summary>
	/// <param name="services">Колекція сервісів.</param>
	/// <returns>Оновлена колекція сервісів.</returns>
	public static IServiceCollection AddProjectFeatureDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);
		return services.AddProjectPersistenceDependencies();
	}
}
