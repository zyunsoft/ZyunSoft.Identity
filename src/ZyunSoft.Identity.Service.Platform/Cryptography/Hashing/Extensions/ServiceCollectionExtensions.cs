using Microsoft.Extensions.DependencyInjection;

using ZyunSoft.Identity.Service.Platform.Cryptography.Hashing.Infrastructure.Extensions;

namespace ZyunSoft.Identity.Service.Platform.Cryptography.Hashing.Extensions;

internal static class ServiceCollectionExtensions
{
	internal static IServiceCollection AddHashingDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);
		return services.AddHashingInfrastructureDependencies();
	}
}
