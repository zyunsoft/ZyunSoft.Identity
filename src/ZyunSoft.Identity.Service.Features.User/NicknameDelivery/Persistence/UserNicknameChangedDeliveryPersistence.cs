using Dapper;

using Npgsql;

using ZyunSoft.Identity.Service.Platform.Database.PostgreSql;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;

namespace ZyunSoft.Identity.Service.Features.User.NicknameDelivery.Persistence;

internal sealed class UserNicknameChangedDeliveryPersistence(
	NpgsqlDataSource dataSource,
	PostgreSqlTransaction transaction) : UserNicknameChangedDeliveryRepository
{
	public override Task EnqueueAsync(UserNicknameChangedDelivery delivery, CancellationToken cancellationToken = default)
	{
		const string sql = """
			INSERT INTO user_nickname_changed_deliveries
				(id, external_user_id, previous_nickname, nickname, project_id, attempt_count, next_attempt_at, expires_at, last_error)
			VALUES
				(@Id, @ExternalUserId, @PreviousNickname, @Nickname, @ProjectId, @AttemptCount, @NextAttemptAt, @ExpiresAt, @LastError);
			""";
		return ExecuteAsync(sql, ToParameters(delivery), cancellationToken);
	}

	public override async Task<IReadOnlyCollection<UserNicknameChangedDelivery>> ClaimDueAsync(DateTimeOffset now, DateTimeOffset leaseUntil, int limit, CancellationToken cancellationToken = default)
	{
		const string sql = """
			WITH due AS
			(
				SELECT id FROM user_nickname_changed_deliveries
				WHERE next_attempt_at <= @Now AND expires_at > @Now
				ORDER BY next_attempt_at
				FOR UPDATE SKIP LOCKED
				LIMIT @Limit
			)
			UPDATE user_nickname_changed_deliveries delivery
			SET attempt_count = delivery.attempt_count + 1, next_attempt_at = @LeaseUntil
			FROM due WHERE delivery.id = due.id
			RETURNING delivery.id AS Id, delivery.external_user_id AS ExternalUserId,
				delivery.previous_nickname AS PreviousNickname, delivery.nickname AS Nickname,
				delivery.project_id AS ProjectId, delivery.attempt_count AS AttemptCount,
				delivery.next_attempt_at AS NextAttemptAt, delivery.expires_at AS ExpiresAt,
				delivery.last_error AS LastError;
			""";
		await using NpgsqlConnection connection = dataSource.CreateConnection();
		IEnumerable<UserNicknameChangedDeliveryModel> models = await connection.QueryAsync<UserNicknameChangedDeliveryModel>(
			new CommandDefinition(sql, new { Now = now.UtcDateTime, LeaseUntil = leaseUntil.UtcDateTime, Limit = limit }, cancellationToken: cancellationToken));
		return [.. models.Select(ToDomain)];
	}

	public override Task DeleteAsync(Guid deliveryId, CancellationToken cancellationToken = default)
	{
		return ExecuteAsync("DELETE FROM user_nickname_changed_deliveries WHERE id = @DeliveryId;", new { DeliveryId = deliveryId }, cancellationToken);
	}

	public override Task ScheduleRetryAsync(Guid deliveryId, int attemptCount, DateTimeOffset nextAttemptAt, string error, CancellationToken cancellationToken = default)
	{
		const string sql = """
			UPDATE user_nickname_changed_deliveries
			SET attempt_count = @AttemptCount, next_attempt_at = @NextAttemptAt, last_error = @Error
			WHERE id = @DeliveryId;
			""";
		return ExecuteAsync(sql, new { DeliveryId = deliveryId, AttemptCount = attemptCount, NextAttemptAt = nextAttemptAt.UtcDateTime, Error = error }, cancellationToken);
	}

	public override Task DeleteExpiredAsync(DateTimeOffset now, CancellationToken cancellationToken = default)
	{
		return ExecuteAsync("DELETE FROM user_nickname_changed_deliveries WHERE expires_at <= @Now;", new { Now = now.UtcDateTime }, cancellationToken);
	}

	private async Task ExecuteAsync(string sql, object parameters, CancellationToken cancellationToken)
	{
		if (transaction.Connection is { } transactionConnection)
		{
			_ = await transactionConnection.ExecuteAsync(new CommandDefinition(sql, parameters, transaction.Transaction, cancellationToken: cancellationToken));
			return;
		}

		await using NpgsqlConnection connection = dataSource.CreateConnection();
		_ = await connection.ExecuteAsync(new CommandDefinition(sql, parameters, cancellationToken: cancellationToken));
	}

	private static object ToParameters(UserNicknameChangedDelivery delivery)
	{
		return new
		{
			delivery.Id,
			delivery.ExternalUserId,
			delivery.PreviousNickname,
			delivery.Nickname,
			ProjectId = delivery.ProjectId.Value,
			delivery.AttemptCount,
			NextAttemptAt = delivery.NextAttemptAt.UtcDateTime,
			ExpiresAt = delivery.ExpiresAt.UtcDateTime,
			delivery.LastError
		};
	}

	private static UserNicknameChangedDelivery ToDomain(UserNicknameChangedDeliveryModel model)
	{
		return new(
		model.Id, model.ExternalUserId, model.PreviousNickname, model.Nickname, new ProjectId(model.ProjectId), model.AttemptCount,
		new DateTimeOffset(DateTime.SpecifyKind(model.NextAttemptAt, DateTimeKind.Utc)),
		new DateTimeOffset(DateTime.SpecifyKind(model.ExpiresAt, DateTimeKind.Utc)), model.LastError);
	}

	private sealed record UserNicknameChangedDeliveryModel(Guid Id, Guid ExternalUserId, string PreviousNickname, string Nickname, long ProjectId, int AttemptCount, DateTime NextAttemptAt, DateTime ExpiresAt, string? LastError);
}
