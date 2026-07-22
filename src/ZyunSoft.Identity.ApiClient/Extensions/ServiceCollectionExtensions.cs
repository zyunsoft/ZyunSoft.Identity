using Microsoft.Extensions.DependencyInjection;

using ZyunSoft.Identity.ApiClient.Configuration;

namespace ZyunSoft.Identity.ApiClient.Extensions;

/// <summary>
/// Розширення для реєстрації API-клієнта Identity.
/// </summary>
public static class ServiceCollectionExtensions
{
	/// <summary>
	/// Додає типізований клієнт ZyunSoft Identity.
	/// </summary>
	/// <param name="services">Колекція сервісів.</param>
	/// <param name="configure">Налаштування підключення до Identity.</param>
	/// <returns>Оновлена колекція сервісів.</returns>
	public static IServiceCollection AddZyunSoftIdentityClient(
		this IServiceCollection services,
		Action<IdentityClientOptions> configure)
	{
		ArgumentNullException.ThrowIfNull(services);
		ArgumentNullException.ThrowIfNull(configure);

		IdentityClientOptions options = new();
		configure(options);
		IdentityClientOptionsValidator.Validate(options);

		_ = services.AddSingleton(options);
		_ = services.AddZyunSoftIdentityClientFactory();
		_ = services.AddTransient(serviceProvider => serviceProvider
			.GetRequiredService<IdentityClientFactory>()
			.Create(serviceProvider.GetRequiredService<IdentityClientOptions>()));
		return services;
	}

	/// <summary>
	/// Додає фабрику клієнтів для сценаріїв, де credentials проєкта визначаються під час запиту.
	/// </summary>
	/// <param name="services">Колекція сервісів.</param>
	/// <returns>Оновлена колекція сервісів.</returns>
	public static IServiceCollection AddZyunSoftIdentityClientFactory(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		_ = services.AddHttpClient(IdentityClientFactory.HttpClientName);
		_ = services.AddSingleton<IdentityClientFactory>();
		return services;
	}
}
