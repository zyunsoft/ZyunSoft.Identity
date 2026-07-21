using ZyunSoft.Identity.Service.Features.User;
using ZyunSoft.Identity.Service.Features.User.Notifications;
using ZyunSoft.Identity.Service.Features.User.Notifications.Delivery;

namespace ZyunSoft.Identity.Service.Workflows.UserNotifications;

/// <summary>Канальна реалізація доставки користувацького сповіщення.</summary>
public abstract class UserNotificationSender
{
	/// <summary>Канал, який обслуговує sender.</summary>
	public abstract UserNotificationChannel Channel { get; }

	/// <summary>Надсилає одне повідомлення користувачу.</summary>
	public abstract Task SendAsync(
		User user,
		UserNotificationDelivery delivery,
		CancellationToken cancellationToken = default);
}
