namespace ZyunSoft.Identity.Service.Features.User.NicknameDelivery;

/// <summary>Репозиторій outbox-подій зміни нікнейма.</summary>
public abstract class UserNicknameChangedDeliveryRepository
{
	/// <summary>Додає подію до outbox.</summary>
	public abstract Task EnqueueAsync(UserNicknameChangedDelivery delivery, CancellationToken cancellationToken = default);
	/// <summary>Захоплює події для доставки.</summary>
	public abstract Task<IReadOnlyCollection<UserNicknameChangedDelivery>> ClaimDueAsync(DateTimeOffset now, DateTimeOffset leaseUntil, int limit, CancellationToken cancellationToken = default);
	/// <summary>Видаляє доставлену подію.</summary>
	public abstract Task DeleteAsync(Guid deliveryId, CancellationToken cancellationToken = default);
	/// <summary>Призначає повторну спробу доставки.</summary>
	public abstract Task ScheduleRetryAsync(Guid deliveryId, int attemptCount, DateTimeOffset nextAttemptAt, string error, CancellationToken cancellationToken = default);
	/// <summary>Видаляє прострочені події доставки.</summary>
	public abstract Task DeleteExpiredAsync(DateTimeOffset now, CancellationToken cancellationToken = default);
}
