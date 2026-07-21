using Dapper;

using Npgsql;

using ZyunSoft.Identity.Service.Platform.Database.PostgreSql;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;

namespace ZyunSoft.Identity.Service.Features.User.Notifications.Delivery.Persistence;

internal sealed class UserNotificationDeliveryPersistence(
	NpgsqlDataSource dataSource,
	PostgreSqlTransaction transaction) : UserNotificationDeliveryRepository
{
	public override Task EnqueueAsync(UserNotificationDelivery delivery, CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(delivery);
		const string sql = """
			INSERT INTO user_notification_deliveries
				(id, user_id, channel, notification_type, payload, attempt_count, next_attempt_at, expires_at, last_error)
			VALUES
				(@Id, @UserId, @Channel, @NotificationType, CAST(@Payload AS jsonb), @AttemptCount, @NextAttemptAt, @ExpiresAt, @LastError);
			""";
		return ExecuteAsync(sql, ToParameters(delivery), cancellationToken);
	}

	public override async Task<IReadOnlyCollection<UserNotificationDelivery>> ClaimDueAsync(
		DateTimeOffset now,
		DateTimeOffset leaseUntil,
		int limit,
		CancellationToken cancellationToken = default)
	{
		const string sql = """
			WITH due AS
			(
				SELECT id
				FROM user_notification_deliveries
				WHERE next_attempt_at <= @Now AND expires_at > @Now
				ORDER BY next_attempt_at
				FOR UPDATE SKIP LOCKED
				LIMIT @Limit
			)
			UPDATE user_notification_deliveries delivery
			SET attempt_count = delivery.attempt_count + 1,
				next_attempt_at = @LeaseUntil
			FROM due
			WHERE delivery.id = due.id
			RETURNING delivery.id AS Id, delivery.user_id AS UserId, delivery.channel AS Channel,
				delivery.notification_type AS NotificationType, delivery.payload::text AS Payload,
				delivery.attempt_count AS AttemptCount, delivery.next_attempt_at AS NextAttemptAt,
				delivery.expires_at AS ExpiresAt, delivery.last_error AS LastError;
			""";
		await using NpgsqlConnection connection = dataSource.CreateConnection();
		IEnumerable<DeliveryModel> models = await connection.QueryAsync<DeliveryModel>(new CommandDefinition(
			sql,
			new { Now = now.UtcDateTime, LeaseUntil = leaseUntil.UtcDateTime, Limit = limit },
			cancellationToken: cancellationToken));
		return [.. models.Select(ToDomain)];
	}

	public override Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
	{
		return ExecuteAsync("DELETE FROM user_notification_deliveries WHERE id = @Id;", new { Id = id }, cancellationToken);
	}

	public override Task ScheduleRetryAsync(
		Guid id,
		int attemptCount,
		DateTimeOffset nextAttemptAt,
		string error,
		CancellationToken cancellationToken = default)
	{
		const string sql = """
			UPDATE user_notification_deliveries
			SET attempt_count = @AttemptCount, next_attempt_at = @NextAttemptAt, last_error = @Error
			WHERE id = @Id;
			""";
		return ExecuteAsync(sql, new { Id = id, AttemptCount = attemptCount, NextAttemptAt = nextAttemptAt.UtcDateTime, Error = error }, cancellationToken);
	}

	public override Task DeleteExpiredAsync(DateTimeOffset now, CancellationToken cancellationToken = default)
	{
		return ExecuteAsync(
			"DELETE FROM user_notification_deliveries WHERE expires_at <= @Now;",
			new { Now = now.UtcDateTime },
			cancellationToken);
	}

	private async Task ExecuteAsync(string sql, object parameters, CancellationToken cancellationToken)
	{
		if (transaction.Connection is { } transactionConnection)
		{
			_ = await transactionConnection.ExecuteAsync(
				new CommandDefinition(sql, parameters, transaction.Transaction, cancellationToken: cancellationToken));
			return;
		}

		await using NpgsqlConnection connection = dataSource.CreateConnection();
		_ = await connection.ExecuteAsync(new CommandDefinition(sql, parameters, cancellationToken: cancellationToken));
	}

	private static object ToParameters(UserNotificationDelivery delivery)
	{
		return new
		{
			delivery.Id,
			UserId = delivery.UserId.Value,
			Channel = (long)delivery.Channel,
			NotificationType = (long)delivery.Type,
			delivery.Payload,
			delivery.AttemptCount,
			NextAttemptAt = delivery.NextAttemptAt.UtcDateTime,
			ExpiresAt = delivery.ExpiresAt.UtcDateTime,
			delivery.LastError
		};
	}

	private static UserNotificationDelivery ToDomain(DeliveryModel model)
	{
		return new UserNotificationDelivery(
			model.Id,
			new UserId(model.UserId),
			(UserNotificationChannel)model.Channel,
			(UserNotificationType)model.NotificationType,
			model.Payload,
			model.AttemptCount,
			new DateTimeOffset(DateTime.SpecifyKind(model.NextAttemptAt, DateTimeKind.Utc)),
			new DateTimeOffset(DateTime.SpecifyKind(model.ExpiresAt, DateTimeKind.Utc)),
			model.LastError);
	}

	private sealed record DeliveryModel(
		Guid Id,
		long UserId,
		long Channel,
		long NotificationType,
		string Payload,
		int AttemptCount,
		DateTime NextAttemptAt,
		DateTime ExpiresAt,
		string? LastError);
}
