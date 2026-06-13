using Microsoft.AspNetCore.DataProtection;

using ZyunSoft.Identity.Service.Infrastructure.Security.Authentication.Extensions;

namespace ZyunSoft.Identity.Service.Infrastructure.Security.Extensions;

internal static class ServiceCollectionExtensions
{
	private const string KeysPathConfigurationKey = "DataProtection:KeysPath";
	private const string DefaultKeysPath = "/var/aspnet/data-protection-keys";

	internal static IServiceCollection AddSecurityDependencies(this IServiceCollection services, IConfiguration configuration)
	{
		return services
			.AddSessionAuthenticationDependencies()
			.AddDataProtectionDependencies(configuration);
	}

	private static IServiceCollection AddDataProtectionDependencies(this IServiceCollection services, IConfiguration configuration)
	{
		var dataProtectionKeysPath = configuration[KeysPathConfigurationKey]
			?? DefaultKeysPath;

		_ = Directory.CreateDirectory(dataProtectionKeysPath);

		_ = services.AddDataProtection()
			.PersistKeysToFileSystem(new(dataProtectionKeysPath));

		return services;
	}
}
