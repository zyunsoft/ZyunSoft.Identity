using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ZyunSoft.Identity.Service.Platform.Security.DataProtection.Extensions;

internal static class ServiceCollectionExtensions
{
	private const string KeysPathConfigurationKey = "DataProtection:KeysPath";
	private const string DefaultKeysPath = "/var/aspnet/data-protection-keys";

	internal static IServiceCollection AddDataProtectionDependencies(this IServiceCollection services, IConfiguration configuration)
	{
		ArgumentNullException.ThrowIfNull(services);
		ArgumentNullException.ThrowIfNull(configuration);

		var keysPath = configuration[KeysPathConfigurationKey] ?? DefaultKeysPath;
		_ = Directory.CreateDirectory(keysPath);
		_ = services.AddDataProtection().PersistKeysToFileSystem(new(keysPath));

		return services;
	}
}
