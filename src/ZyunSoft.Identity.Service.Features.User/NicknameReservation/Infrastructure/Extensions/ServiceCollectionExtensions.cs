using Microsoft.Extensions.DependencyInjection;

namespace ZyunSoft.Identity.Service.Features.User.NicknameReservation.Infrastructure.Extensions;

/// <summary>
/// Розширення для реєстрації сервісу резервації нікнеймів.
/// </summary>
internal static class ServiceCollectionExtensions
{
	/// <summary>
	/// Додає сервіс резервації нікнеймів у контейнер.
	/// </summary>
	/// <param name="services">Колекція сервісів.</param>
	/// <returns>Колекція сервісів.</returns>
	internal static IServiceCollection AddUserNicknameReservationInfrastructureDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		_ = services.AddScoped<UserNicknameReservation, RedisUserNicknameReservation>();

		return services;
	}
}
