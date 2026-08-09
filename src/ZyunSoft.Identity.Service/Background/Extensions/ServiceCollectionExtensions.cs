using ZyunSoft.Identity.Service.Background.AuthFlowCleanup.Extensions;
using ZyunSoft.Identity.Service.Background.AuthFlowDelivery.Extensions;
using ZyunSoft.Identity.Service.Background.ProjectDelivery.Extensions;
using ZyunSoft.Identity.Service.Background.SessionCleanup.Extensions;
using ZyunSoft.Identity.Service.Background.SessionTerminationDelivery.Extensions;
using ZyunSoft.Identity.Service.Background.UserDeletionDelivery.Extensions;
using ZyunSoft.Identity.Service.Background.UserNicknameChangedDelivery.Extensions;
using ZyunSoft.Identity.Service.Background.UserNotificationDelivery.Extensions;
using ZyunSoft.Identity.Service.Background.UserTwoFactorAuthenticationChangedDelivery.Extensions;

namespace ZyunSoft.Identity.Service.Background.Extensions;

internal static class ServiceCollectionExtensions
{
	internal static IServiceCollection AddBackgroundDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		return services
			.AddProjectDeliveryDependencies()
			.AddAuthFlowCleanupBackgroundService()
			.AddAuthFlowDeliveryBackgroundService()
			.AddSessionCleanupBackgroundService()
			.AddSessionTerminationDeliveryBackgroundService()
			.AddUserDeletionDeliveryBackgroundService()
			.AddUserNicknameChangedDeliveryBackgroundService()
			.AddUserTwoFactorAuthenticationChangedDeliveryBackgroundService()
			.AddUserNotificationDeliveryBackgroundService();
	}
}
