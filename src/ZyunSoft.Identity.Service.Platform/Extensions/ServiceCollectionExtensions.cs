using Microsoft.Extensions.Configuration;

using Microsoft.Extensions.DependencyInjection;

using ZyunSoft.Identity.Service.Platform.Cache.Extensions;
using ZyunSoft.Identity.Service.Platform.Cryptography.Extensions;
using ZyunSoft.Identity.Service.Platform.Database.Extensions;
using ZyunSoft.Identity.Service.Platform.Messaging.Extensions;
using ZyunSoft.Identity.Service.Platform.Security.Extensions;
using ZyunSoft.Identity.Service.Platform.Serialization.Extensions;

namespace ZyunSoft.Identity.Service.Platform.Extensions;

internal static class ServiceCollectionExtensions
{
	internal static IServiceCollection AddPlatformDependencies(this IServiceCollection services, IConfiguration configuration)
	{
		return services
			.AddCacheDependencies(configuration)
			.AddCryptographyDependencies()
			.AddDatabaseDependencies(configuration)
			.AddMessagingDependencies(configuration)
			.AddSecurityDependencies(configuration)
			.AddSerializationDependencies();
	}
}
