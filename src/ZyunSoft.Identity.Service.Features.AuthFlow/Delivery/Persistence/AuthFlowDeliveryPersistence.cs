using Dapper;

using Npgsql;

using ZyunSoft.Identity.Service.Platform.Database.PostgreSql;

namespace ZyunSoft.Identity.Service.Features.AuthFlow.Delivery.Persistence;

internal sealed class AuthFlowDeliveryPersistence(
	NpgsqlDataSource dataSource,
	PostgreSqlTransaction transaction) : AuthFlowDeliveryRepository
{
	public override async Task EnqueueAsync(AuthFlowDelivery delivery, CancellationToken cancellationToken = default)
	{
		AuthFlowDeliveryModel model = AuthFlowDeliveryMapper.ToModel(delivery);
		const string sql = """INSERT INTO auth_flow_deliveries (id, flow_id, project_id, event_type, state, attempt_count, next_attempt_at, expires_at, last_error) VALUES (@Id, @FlowId, @ProjectId, @EventType, @State, @AttemptCount, @NextAttemptAt, @ExpiresAt, @LastError) ON CONFLICT (flow_id, event_type) DO NOTHING;""";
		await ExecuteAsync(sql, model, cancellationToken);
	}

	public override async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
	{
		await using NpgsqlConnection connection = dataSource.CreateConnection();
		_ = await connection.ExecuteAsync(new CommandDefinition("DELETE FROM auth_flow_deliveries WHERE id = @Id;", new { Id = id }, cancellationToken: cancellationToken));
	}

	public override async Task<IReadOnlyCollection<AuthFlowDelivery>> ClaimDueAsync(
		DateTimeOffset now,
		DateTimeOffset leaseUntil,
		int limit,
		CancellationToken cancellationToken = default)
	{
		const string sql = """
			WITH due AS
			(
			SELECT id
				FROM auth_flow_deliveries
				WHERE next_attempt_at <= @Now AND expires_at > @Now
				ORDER BY next_attempt_at
				FOR UPDATE SKIP LOCKED
				LIMIT @Limit
			)
			UPDATE auth_flow_deliveries delivery
			SET attempt_count = delivery.attempt_count + 1,
				next_attempt_at = @LeaseUntil
			FROM due
			WHERE delivery.id = due.id
			RETURNING delivery.id AS Id, delivery.flow_id AS FlowId, delivery.project_id AS ProjectId,
				delivery.event_type AS EventType, delivery.state AS State,
				delivery.attempt_count AS AttemptCount,
				delivery.next_attempt_at AS NextAttemptAt, delivery.expires_at AS ExpiresAt,
				delivery.last_error AS LastError;
			""";
		await using NpgsqlConnection connection = dataSource.CreateConnection();
		IEnumerable<AuthFlowDeliveryModel> models = await connection.QueryAsync<AuthFlowDeliveryModel>(
			new CommandDefinition(
				sql,
				new { Now = now.UtcDateTime, LeaseUntil = leaseUntil.UtcDateTime, Limit = limit },
				cancellationToken: cancellationToken));
		return [.. models.Select(AuthFlowDeliveryMapper.ToDomain)];
	}

	public override async Task ScheduleRetryAsync(Guid id, int attemptCount, DateTimeOffset nextAttemptAt, string error, CancellationToken cancellationToken = default)
	{
		const string sql = """UPDATE auth_flow_deliveries SET attempt_count = @AttemptCount, next_attempt_at = @NextAttemptAt, last_error = @Error WHERE id = @Id;""";
		await using NpgsqlConnection connection = dataSource.CreateConnection();
		_ = await connection.ExecuteAsync(
			new CommandDefinition(
				sql,
				new { Id = id, AttemptCount = attemptCount, NextAttemptAt = nextAttemptAt.UtcDateTime, Error = error },
				cancellationToken: cancellationToken));
	}

	public override async Task RequeueConfirmationAsync(AuthFlowId flowId, DateTimeOffset now, CancellationToken cancellationToken = default)
	{
		const string sql = """
			UPDATE auth_flow_deliveries
			SET next_attempt_at = @Now,
				last_error = NULL
			WHERE flow_id = @FlowId AND event_type = 'auth-flow.confirmed' AND expires_at > @Now;
			""";
		await using NpgsqlConnection connection = dataSource.CreateConnection();
		_ = await connection.ExecuteAsync(
			new CommandDefinition(sql, new { FlowId = flowId.Value, Now = now.UtcDateTime }, cancellationToken: cancellationToken));
	}

	public override async Task DeleteExpiredAsync(DateTimeOffset now, CancellationToken cancellationToken = default)
	{
		await using NpgsqlConnection connection = dataSource.CreateConnection();
		_ = await connection.ExecuteAsync(
			new CommandDefinition(
				"DELETE FROM auth_flow_deliveries WHERE expires_at <= @Now;",
				new { Now = now.UtcDateTime },
				cancellationToken: cancellationToken));
	}

	private async Task ExecuteAsync(string sql, object parameters, CancellationToken cancellationToken)
	{
		if (transaction.Connection is { } transactionConnection)
		{
			_ = await transactionConnection.ExecuteAsync(
				new CommandDefinition(sql, parameters, transaction.Transaction, cancellationToken: cancellationToken));
			return;
		}

		await using NpgsqlConnection databaseConnection = dataSource.CreateConnection();
		_ = await databaseConnection.ExecuteAsync(new CommandDefinition(sql, parameters, cancellationToken: cancellationToken));
	}
}
