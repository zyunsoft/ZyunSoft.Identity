using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;

using Microsoft.Extensions.DependencyInjection;

namespace ZyunSoft.Identity.Service.Platform.Security.DataProtection.Extensions;

internal static class ServiceCollectionExtensions
{
	private const string ApplicationName = "ZyunSoft.Identity";

	internal static IServiceCollection AddDataProtectionDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		_ = services.AddSingleton<PostgreSqlXmlRepository>();

		_ = services
			.AddDataProtection()
			.SetApplicationName(ApplicationName);

		_ = services
			.AddOptions<KeyManagementOptions>()
			.Configure<PostgreSqlXmlRepository>(
				static (options, repository) =>
				{
					options.XmlRepository = repository;
				});

		return services;
	}
}
