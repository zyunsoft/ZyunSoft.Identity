using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;

namespace ZyunSoft.Identity.Service.Features.User.Notifications;

/// <summary>Підписка користувача на один тип сповіщення в одному каналі.</summary>
/// <param name="UserId">Користувач.</param>
/// <param name="Channel">Канал доставки.</param>
/// <param name="Type">Тип події.</param>
public sealed record UserNotificationSubscription(
	UserId UserId,
	UserNotificationChannel Channel,
	UserNotificationType Type);
