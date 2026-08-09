using Microsoft.Extensions.DependencyInjection;

using ZyunSoft.Identity.Service.Features.User.AccountDeletion.Extensions;
using ZyunSoft.Identity.Service.Features.User.DeletionDelivery.Extensions;
using ZyunSoft.Identity.Service.Features.User.NicknameDelivery.Extensions;
using ZyunSoft.Identity.Service.Features.User.NicknameReservation.Extensions;
using ZyunSoft.Identity.Service.Features.User.Notifications.Extensions;
using ZyunSoft.Identity.Service.Features.User.Persistence.Extensions;
using ZyunSoft.Identity.Service.Features.User.TwoFactorAuthentication.Extensions;
using ZyunSoft.Identity.Service.Features.User.TwoFactorDelivery.Extensions;

namespace ZyunSoft.Identity.Service.Features.User.Extensions;

/// <summary>Розширення реєстрації feature User.</summary>
public static class ServiceCollectionExtensions
{
	/// <summary>Реєструє залежності feature User.</summary>
	/// <param name="services">Колекція сервісів.</param>
	/// <returns>Оновлена колекція сервісів.</returns>
	public static IServiceCollection AddUserFeatureDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);
		return services
			.AddUserAccountDeletionDependencies()
			.AddUserDeletionDeliveryDependencies()
			.AddUserNicknameDeliveryDependencies()
			.AddUserPersistenceDependencies()
			.AddUserNicknameReservationDependencies()
			.AddUserNotificationDependencies()
			.AddUserTotpDependencies()
			.AddUserTwoFactorDeliveryDependencies();
	}
}
