namespace ZyunSoft.Identity.Service.Features.Session.Delivery;

/// <summary>Репозиторій outbox подій завершення сесії.</summary>
public abstract class SessionTerminationDeliveryRepository
{
	/// <summary>Додає подію до outbox.</summary>
	public abstract Task EnqueueAsync(SessionTerminationDelivery delivery, CancellationToken cancellationToken = default);
	/// <summary>Захоплює події для доставки.</summary>
	public abstract Task<IReadOnlyCollection<SessionTerminationDelivery>> ClaimDueAsync(DateTimeOffset now, DateTimeOffset leaseUntil, int limit, CancellationToken cancellationToken = default);
	/// <summary>Видаляє доставлену подію.</summary>
	public abstract Task DeleteAsync(SessionId sessionId, CancellationToken cancellationToken = default);
	/// <summary>Призначає повторну спробу доставки.</summary>
	public abstract Task ScheduleRetryAsync(SessionId sessionId, int attemptCount, DateTimeOffset nextAttemptAt, string error, CancellationToken cancellationToken = default);
	/// <summary>Видаляє прострочені події доставки.</summary>
	public abstract Task DeleteExpiredAsync(DateTimeOffset now, CancellationToken cancellationToken = default);
}
