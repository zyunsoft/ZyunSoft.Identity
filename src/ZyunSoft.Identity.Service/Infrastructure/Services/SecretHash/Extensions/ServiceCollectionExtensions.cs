using ZyunSoft.Identity.Service.Application.Services;

namespace ZyunSoft.Identity.Service.Infrastructure.Services.SecretHash.Extensions;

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
	internal static IServiceCollection AddInfrastructureServicesSecretHashDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		_ = services.AddSingleton<ISecretHashService, SecretHashService>();

		return services;
	}
}
