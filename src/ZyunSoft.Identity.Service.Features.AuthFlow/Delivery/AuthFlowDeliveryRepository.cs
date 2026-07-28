namespace ZyunSoft.Identity.Service.Features.AuthFlow.Delivery;

/// <summary>Сховище outbox доставок auth flow.</summary>
public abstract class AuthFlowDeliveryRepository
{
	/// <summary>Додає доставку до outbox.</summary>
	/// <param name="delivery">Запис доставки.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	public abstract Task EnqueueAsync(AuthFlowDelivery delivery, CancellationToken cancellationToken = default);

	/// <summary>Видаляє завершену доставку.</summary>
	/// <param name="id">Ідентифікатор доставки.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	public abstract Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);

	/// <summary>Захоплює доставки для безпечного виконання одним екземпляром сервісу.</summary>
	/// <param name="now">Поточний момент часу.</param>
	/// <param name="leaseUntil">Момент, після якого незавершену спробу зможе повторити інший екземпляр.</param>
	/// <param name="limit">Максимальна кількість записів.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Захоплені записи outbox.</returns>
	public abstract Task<IReadOnlyCollection<AuthFlowDelivery>> ClaimDueAsync(
		DateTimeOffset now,
		DateTimeOffset leaseUntil,
		int limit,
		CancellationToken cancellationToken = default);

	/// <summary>Планує повторну доставку після помилки.</summary>
	/// <param name="id">Ідентифікатор доставки.</param>
	/// <param name="attemptCount">Кількість виконаних спроб.</param>
	/// <param name="nextAttemptAt">Час наступної спроби.</param>
	/// <param name="error">Опис помилки.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	public abstract Task ScheduleRetryAsync(Guid id, int attemptCount, DateTimeOffset nextAttemptAt, string error, CancellationToken cancellationToken = default);

	/// <summary>Повертає доставку підтвердження до черги для негайної повторної спроби.</summary>
	/// <param name="flowId">Ідентифікатор flow.</param>
	/// <param name="now">Поточний момент часу.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	public abstract Task RequeueConfirmationAsync(AuthFlowId flowId, DateTimeOffset now, CancellationToken cancellationToken = default);

	/// <summary>Видаляє прострочені записи outbox.</summary>
	/// <param name="now">Поточний момент часу.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	public abstract Task DeleteExpiredAsync(DateTimeOffset now, CancellationToken cancellationToken = default);
}
