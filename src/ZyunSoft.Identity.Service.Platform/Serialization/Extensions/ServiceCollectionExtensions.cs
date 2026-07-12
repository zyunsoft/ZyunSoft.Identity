using Microsoft.Extensions.DependencyInjection;

using ZyunSoft.Identity.Service.Platform.Serialization.Json.Extensions;

namespace ZyunSoft.Identity.Service.Platform.Serialization.Extensions;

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

		return services.AddJsonSerializationDependencies();
	}
}
