using ZyunSoft.Identity.Service.Application.Features.User.Services;

namespace ZyunSoft.Identity.Service.Infrastructure.Services.User.NicknameReservation.Extensions;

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
	internal static IServiceCollection AddInfrastructureServicesUserNicknameReservationDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		_ = services.AddScoped<UserNicknameReservationService, RedisUserNicknameReservationService>();

		return services;
	}
}
