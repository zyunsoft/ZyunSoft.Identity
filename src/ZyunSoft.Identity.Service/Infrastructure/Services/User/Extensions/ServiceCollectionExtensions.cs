using ZyunSoft.Identity.Service.Application.Services.User;

namespace ZyunSoft.Identity.Service.Infrastructure.Services.User.Extensions;

/// <summary>
/// Розширення для реєстрації user-сервісів інфраструктурного шару.
/// </summary>
internal static class ServiceCollectionExtensions
{
	/// <summary>
	/// Додає user-сервіси в контейнер.
	/// </summary>
	/// <param name="services">Колекція сервісів.</param>
	/// <returns>Колекція сервісів.</returns>
	internal static IServiceCollection AddInfrastructureServicesUserDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		_ = services.AddSingleton<IUserNicknameReservationService, UserNicknameReservationService>();

		return services;
	}
}
