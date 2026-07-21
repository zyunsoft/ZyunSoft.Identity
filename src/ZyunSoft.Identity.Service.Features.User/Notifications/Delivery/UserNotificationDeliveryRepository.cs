namespace ZyunSoft.Identity.Service.Features.User.Notifications.Delivery;

/// <summary>Зберігає outbox користувацьких сповіщень.</summary>
public abstract class UserNotificationDeliveryRepository
{
	/// <summary>Додає повідомлення до outbox.</summary>
	public abstract Task EnqueueAsync(UserNotificationDelivery delivery, CancellationToken cancellationToken = default);

	/// <summary>Захоплює готові до доставки повідомлення.</summary>
	public abstract Task<IReadOnlyCollection<UserNotificationDelivery>> ClaimDueAsync(
		DateTimeOffset now,
		DateTimeOffset leaseUntil,
		int limit,
		CancellationToken cancellationToken = default);

	/// <summary>Видаляє доставлене повідомлення.</summary>
	public abstract Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);

	/// <summary>Планує повторну спробу.</summary>
	public abstract Task ScheduleRetryAsync(
		Guid id,
		int attemptCount,
		DateTimeOffset nextAttemptAt,
		string error,
		CancellationToken cancellationToken = default);

	/// <summary>Видаляє прострочені повідомлення.</summary>
	public abstract Task DeleteExpiredAsync(DateTimeOffset now, CancellationToken cancellationToken = default);
}
