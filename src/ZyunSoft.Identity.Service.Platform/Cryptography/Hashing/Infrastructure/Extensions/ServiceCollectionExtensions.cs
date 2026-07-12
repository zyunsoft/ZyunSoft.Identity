using Microsoft.Extensions.DependencyInjection;

namespace ZyunSoft.Identity.Service.Platform.Cryptography.Hashing.Infrastructure.Extensions;

/// <summary>
/// Розширення для реєстрації сервісів створення хешу секрету.
/// </summary>
internal static class ServiceCollectionExtensions
{
	/// <summary>
	/// Додає сервіси хешу секрету в контейнер.
	/// </summary>
	/// <param name="services">Колекція сервісів.</param>
	/// <returns>Колекція сервісів.</returns>
	internal static IServiceCollection AddHashingInfrastructureDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		_ = services.AddSingleton<ISecretHasher, SecretHasher>();

		return services;
	}
}
