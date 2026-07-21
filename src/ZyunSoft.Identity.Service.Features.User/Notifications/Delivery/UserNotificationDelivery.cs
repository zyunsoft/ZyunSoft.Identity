using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;

namespace ZyunSoft.Identity.Service.Features.User.Notifications.Delivery;

/// <summary>Outbox-запис доставки користувацького сповіщення.</summary>
public sealed record UserNotificationDelivery(
	Guid Id,
	UserId UserId,
	UserNotificationChannel Channel,
	UserNotificationType Type,
	string Payload,
	int AttemptCount,
	DateTimeOffset NextAttemptAt,
	DateTimeOffset ExpiresAt,
	string? LastError);
