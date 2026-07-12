using Microsoft.Extensions.DependencyInjection;

using ZyunSoft.Identity.Service.Features.Session.Persistence.Extensions;

namespace ZyunSoft.Identity.Service.Features.Session.Extensions;

internal static class ServiceCollectionExtensions
{
	internal static IServiceCollection AddSessionDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);
		return services.AddSessionPersistenceDependencies();
	}
}
