using System.Text.Json;

namespace ZyunSoft.Identity.Service.Infrastructure.Serialization.Extensions;

/// <summary>
/// Розширення для реєстрації серіалізації інфраструктури.
/// </summary>
internal static class ServiceCollectionExtensions
{
	/// <summary>
	/// Додає інфраструктурні JSON-налаштування.
	/// </summary>
	/// <param name="services">Колекція сервісів.</param>
	/// <returns>Колекція сервісів.</returns>
	internal static IServiceCollection AddSerializationDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		_ = services.AddSingleton(CreateJsonSerializerOptions());

		return services;
	}

	private static JsonSerializerOptions CreateJsonSerializerOptions()
	{
		JsonSerializerOptions options = new(JsonSerializerDefaults.Web);
		options.Converters.Add(new IpAddressJsonConverter());
		return options;
	}
}
