using System.Text.Json;

using Microsoft.Extensions.DependencyInjection;

namespace ZyunSoft.Identity.Service.Platform.Serialization.Json.Extensions;

internal static class ServiceCollectionExtensions
{
	internal static IServiceCollection AddJsonSerializationDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		JsonSerializerOptions options = new(JsonSerializerDefaults.Web);
		options.Converters.Add(new IpAddressJsonConverter());
		_ = services.AddSingleton(options);

		return services;
	}
}
