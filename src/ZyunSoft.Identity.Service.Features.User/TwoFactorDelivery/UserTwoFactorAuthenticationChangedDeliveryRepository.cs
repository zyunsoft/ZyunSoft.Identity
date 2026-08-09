namespace ZyunSoft.Identity.Service.Features.User.TwoFactorDelivery;

/// <summary>Репозиторій outbox-подій зміни двоетапної перевірки.</summary>
public abstract class UserTwoFactorAuthenticationChangedDeliveryRepository
{
	/// <summary>Додає подію до outbox.</summary>
	public abstract Task EnqueueAsync(UserTwoFactorAuthenticationChangedDelivery delivery, CancellationToken cancellationToken = default);
	/// <summary>Захоплює події для доставки.</summary>
	public abstract Task<IReadOnlyCollection<UserTwoFactorAuthenticationChangedDelivery>> ClaimDueAsync(DateTimeOffset now, DateTimeOffset leaseUntil, int limit, CancellationToken cancellationToken = default);
	/// <summary>Видаляє доставлену подію.</summary>
	public abstract Task DeleteAsync(Guid deliveryId, CancellationToken cancellationToken = default);
	/// <summary>Планує повторну спробу доставки.</summary>
	public abstract Task ScheduleRetryAsync(Guid deliveryId, int attemptCount, DateTimeOffset nextAttemptAt, string error, CancellationToken cancellationToken = default);
	/// <summary>Видаляє прострочені події.</summary>
	public abstract Task DeleteExpiredAsync(DateTimeOffset now, CancellationToken cancellationToken = default);
}
