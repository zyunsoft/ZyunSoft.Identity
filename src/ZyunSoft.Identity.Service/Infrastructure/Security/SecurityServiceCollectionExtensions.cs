using Microsoft.AspNetCore.DataProtection;

namespace ZyunSoft.Identity.Service.Infrastructure.Security;

internal static class SecurityServiceCollectionExtensions
{
	private const string KeysPathConfigurationKey = "DataProtection:KeysPath";
	private const string DefaultKeysPath = "/var/aspnet/data-protection-keys";

	internal static IServiceCollection AddSecurityDependencies(this IServiceCollection services, IConfiguration configuration)
	{
		return services
			.AddDataProtectionDependencies(configuration);
	}

	private static IServiceCollection AddDataProtectionDependencies(this IServiceCollection services, IConfiguration configuration)
	{
		var dataProtectionKeysPath = configuration[KeysPathConfigurationKey]
			?? DefaultKeysPath;

		_ = Directory.CreateDirectory(dataProtectionKeysPath);

		_ = services.AddDataProtection()
			.PersistKeysToFileSystem(new DirectoryInfo(dataProtectionKeysPath));

		return services;
	}
}
