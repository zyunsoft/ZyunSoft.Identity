using Microsoft.Extensions.DependencyInjection;

using ZyunSoft.Identity.Service.Platform.Cryptography.Hashing.Extensions;

namespace ZyunSoft.Identity.Service.Platform.Cryptography.Extensions;

internal static class ServiceCollectionExtensions
{
	internal static IServiceCollection AddCryptographyDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);
		return services.AddHashingDependencies();
	}
}
