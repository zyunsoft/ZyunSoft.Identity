using Dapper;

using Npgsql;

using ZyunSoft.Identity.Service.Platform.Database.PostgreSql;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;

namespace ZyunSoft.Identity.Service.Features.Session.Delivery.Persistence;

internal sealed class SessionTerminationDeliveryPersistence(
	NpgsqlDataSource dataSource,
	PostgreSqlTransaction transaction) : SessionTerminationDeliveryRepository
{
	public override Task EnqueueAsync(SessionTerminationDelivery delivery, CancellationToken cancellationToken = default)
	{
		const string sql = """
			INSERT INTO session_termination_deliveries
				(id, session_id, project_id, attempt_count, next_attempt_at, expires_at, last_error)
			VALUES
				(@Id, @SessionId, @ProjectId, @AttemptCount, @NextAttemptAt, @ExpiresAt, @LastError)
			ON CONFLICT (session_id) DO NOTHING;
			""";
		return ExecuteAsync(sql, ToParameters(delivery), cancellationToken);
	}

	public override async Task<IReadOnlyCollection<SessionTerminationDelivery>> ClaimDueAsync(
		DateTimeOffset now,
		DateTimeOffset leaseUntil,
		int limit,
		CancellationToken cancellationToken = default)
	{
		const string sql = """
			WITH due AS
			(
				SELECT session_id
				FROM session_termination_deliveries
				WHERE next_attempt_at <= @Now AND expires_at > @Now
				ORDER BY next_attempt_at
				FOR UPDATE SKIP LOCKED
				LIMIT @Limit
			)
			UPDATE session_termination_deliveries delivery
			SET attempt_count = delivery.attempt_count + 1,
				next_attempt_at = @LeaseUntil
			FROM due
			WHERE delivery.session_id = due.session_id
			RETURNING delivery.id AS Id, delivery.session_id AS SessionId,
				delivery.project_id AS ProjectId, delivery.attempt_count AS AttemptCount,
				delivery.next_attempt_at AS NextAttemptAt, delivery.expires_at AS ExpiresAt,
				delivery.last_error AS LastError;
			""";
		await using NpgsqlConnection connection = dataSource.CreateConnection();
		IEnumerable<SessionTerminationDeliveryModel> models = await connection.QueryAsync<SessionTerminationDeliveryModel>(
			new CommandDefinition(
				sql,
				new { Now = now.UtcDateTime, LeaseUntil = leaseUntil.UtcDateTime, Limit = limit },
				cancellationToken: cancellationToken));
		return [.. models.Select(ToDomain)];
	}

	public override Task DeleteAsync(SessionId sessionId, CancellationToken cancellationToken = default)
	{
		return ExecuteAsync(
			"DELETE FROM session_termination_deliveries WHERE session_id = @SessionId;",
			new { SessionId = sessionId.Value },
			cancellationToken);
	}

	public override Task ScheduleRetryAsync(
		SessionId sessionId,
		int attemptCount,
		DateTimeOffset nextAttemptAt,
		string error,
		CancellationToken cancellationToken = default)
	{
		const string sql = """
			UPDATE session_termination_deliveries
			SET attempt_count = @AttemptCount, next_attempt_at = @NextAttemptAt, last_error = @Error
			WHERE session_id = @SessionId;
			""";
		return ExecuteAsync(
			sql,
			new { SessionId = sessionId.Value, AttemptCount = attemptCount, NextAttemptAt = nextAttemptAt.UtcDateTime, Error = error },
			cancellationToken);
	}

	public override Task DeleteExpiredAsync(DateTimeOffset now, CancellationToken cancellationToken = default)
	{
		return ExecuteAsync(
			"DELETE FROM session_termination_deliveries WHERE expires_at <= @Now;",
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

	private static object ToParameters(SessionTerminationDelivery delivery)
	{
		return new
		{
			delivery.Id,
			SessionId = delivery.SessionId.Value,
			ProjectId = delivery.ProjectId.Value,
			delivery.AttemptCount,
			NextAttemptAt = delivery.NextAttemptAt.UtcDateTime,
			ExpiresAt = delivery.ExpiresAt.UtcDateTime,
			delivery.LastError
		};
	}

	private static SessionTerminationDelivery ToDomain(SessionTerminationDeliveryModel model)
	{
		return new SessionTerminationDelivery(
			model.Id,
			new SessionId(model.SessionId),
			new ProjectId(model.ProjectId),
			model.AttemptCount,
			new DateTimeOffset(DateTime.SpecifyKind(model.NextAttemptAt, DateTimeKind.Utc)),
			new DateTimeOffset(DateTime.SpecifyKind(model.ExpiresAt, DateTimeKind.Utc)),
			model.LastError);
	}

	private sealed record SessionTerminationDeliveryModel(
		Guid Id,
		Guid SessionId,
		long ProjectId,
		int AttemptCount,
		DateTime NextAttemptAt,
		DateTime ExpiresAt,
		string? LastError);
}
