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
		Validate(options);

		_ = services.AddSingleton(options);
		_ = services.AddHttpClient(nameof(IdentityClient), httpClient => httpClient.BaseAddress = options.BaseAddress)
			.AddTypedClient((httpClient, serviceProvider) =>
			{
				IdentityClientOptions configuredOptions = serviceProvider.GetRequiredService<IdentityClientOptions>();
				return new IdentityClient(httpClient, configuredOptions.ProjectExternalId, configuredOptions.ProjectSecret!);
			});
		return services;
	}

	private static void Validate(IdentityClientOptions options)
	{
		ArgumentNullException.ThrowIfNull(options);
		if (options.BaseAddress is null || !options.BaseAddress.IsAbsoluteUri)
		{
			throw new InvalidOperationException("Базова адреса Identity має бути абсолютним URI.");
		}

		if (options.ProjectExternalId == Guid.Empty)
		{
			throw new InvalidOperationException("Зовнішній ідентифікатор проєкта не налаштовано.");
		}

		if (string.IsNullOrWhiteSpace(options.ProjectSecret))
		{
			throw new InvalidOperationException("Секрет проєкта не налаштовано.");
		}
	}
}
