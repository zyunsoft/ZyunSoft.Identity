using Microsoft.Extensions.DependencyInjection;

using ZyunSoft.Identity.Service.Features.Project.Persistence.Extensions;

namespace ZyunSoft.Identity.Service.Features.Project.Extensions;

internal static class ServiceCollectionExtensions
{
	internal static IServiceCollection AddProjectDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);
		return services.AddProjectPersistenceDependencies();
	}
}
