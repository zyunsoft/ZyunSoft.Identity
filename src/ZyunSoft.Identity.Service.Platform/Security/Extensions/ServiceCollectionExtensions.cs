using Microsoft.Extensions.Configuration;

using Microsoft.Extensions.DependencyInjection;

using ZyunSoft.Identity.Service.Platform.Security.DataProtection.Extensions;

namespace ZyunSoft.Identity.Service.Platform.Security.Extensions;

internal static class ServiceCollectionExtensions
{
	internal static IServiceCollection AddSecurityDependencies(this IServiceCollection services, IConfiguration configuration)
	{
		ArgumentNullException.ThrowIfNull(services);
		ArgumentNullException.ThrowIfNull(configuration);

		return services.AddDataProtectionDependencies(configuration);
	}
}
