using Microsoft.AspNetCore.DataProtection;

namespace ZyunSoft.Identity.Service.Dependencies;

internal static class DataProtectionDependency
{
	private const string KeysPathConfigurationKey = "DataProtection:KeysPath";
	private const string DefaultKeysPath = "/var/aspnet/data-protection-keys";

	internal static IServiceCollection AddPersistentDataProtection(this IServiceCollection services, IConfiguration configuration)
	{
		var dataProtectionKeysPath = configuration[KeysPathConfigurationKey]
			?? DefaultKeysPath;

		_ = Directory.CreateDirectory(dataProtectionKeysPath);

		_ = services.AddDataProtection()
			.PersistKeysToFileSystem(new DirectoryInfo(dataProtectionKeysPath));

		return services;
	}
}
