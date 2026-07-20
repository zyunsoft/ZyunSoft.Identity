using Dapper;

using Npgsql;

using ZyunSoft.Identity.Service.Platform.Database.PostgreSql;

namespace ZyunSoft.Identity.Service.Features.Session.Persistence;

/// <summary>
/// Persistence-реалізація для сесій.
/// </summary>
internal sealed class SessionPersistence(
	NpgsqlDataSource dataSource,
	SessionCache sessionCache,
	PostgreSqlTransaction transaction) : SessionRepository
{
	private const string SelectByIdSql = """
		SELECT
			id AS Id,
			user_id AS UserId,
			project_id AS ProjectId,
			provider AS Provider,
			secret_hash AS SecretHash,
			created_at AS CreatedAt,
			last_renewed_at AS LastRenewedAt,
			expires_at AS ExpiresAt
		FROM sessions
		WHERE id = @Id;
		""";

	private const string InsertSql = """
		INSERT INTO sessions (
			id,
			user_id,
			project_id,
			provider,
			secret_hash,
			created_at,
			last_renewed_at,
			expires_at
		)
		VALUES (
			@Id,
			@UserId,
			@ProjectId,
			@Provider,
			@SecretHash,
			@CreatedAt,
			@LastRenewedAt,
			@ExpiresAt
		)
		ON CONFLICT (id) DO UPDATE SET
			user_id = EXCLUDED.user_id,
			project_id = EXCLUDED.project_id,
			provider = EXCLUDED.provider,
			secret_hash = EXCLUDED.secret_hash,
			last_renewed_at = EXCLUDED.last_renewed_at,
			expires_at = EXCLUDED.expires_at;
		""";

	private const string DeleteByIdSql = """
		DELETE FROM sessions
		WHERE id = @Id;
		""";

	private const string DeleteExpiredSql = """
		DELETE FROM sessions
		WHERE expires_at <= @Now;
		""";

	/// <inheritdoc />
	public override async Task<Session?> FindByIdAsync(SessionId id, CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(id);

		SessionModel? cachedModel = await sessionCache.FindByIdAsync(id.Value, cancellationToken);
		if (cachedModel is not null)
		{
			return await GetByModelOrRemoveExpiredAsync(cachedModel, cancellationToken);
		}

		SessionModel? model = await LoadSessionModelAsync(
			SelectByIdSql,
			new { Id = id.Value },
			cancellationToken: cancellationToken);
		if (model is null)
		{
			return null;
		}
		return await GetByModelOrRemoveExpiredAsync(model, cancellationToken);
	}

	/// <inheritdoc />
	public override async Task<SessionId> SaveAsync(
		SessionData data,
		SessionId? id = null,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(data);

		SessionId actualId = id ?? SessionId.NewId();
		SessionModel model = SessionMapper.ToModel(data, actualId);
		SessionModel? storedModel = await sessionCache.FindByIdAsync(model.Id, cancellationToken)
			?? await LoadSessionModelAsync(
				SelectByIdSql,
				new { model.Id },
				cancellationToken: cancellationToken);

		if (storedModel is not null && storedModel == model)
		{
			return actualId;
		}

		await ExecuteAsync(InsertSql, model, cancellationToken);
		await StoreCacheAfterCommitAsync(model, cancellationToken);
		return actualId;
	}

	/// <inheritdoc />
	public override async Task DeleteAsync(SessionId id, CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(id);

		await ExecuteAsync(DeleteByIdSql, new { Id = id.Value }, cancellationToken);
		await RemoveCacheAfterCommitAsync(id.Value, cancellationToken);
	}

	/// <inheritdoc />
	public override Task DeleteExpiredAsync(DateTimeOffset now, CancellationToken cancellationToken = default)
	{
		return ExecuteAsync(DeleteExpiredSql, new { Now = now.UtcDateTime }, cancellationToken);
	}

	private async Task<SessionModel?> LoadSessionModelAsync(
		string sql,
		object parameters,
		CancellationToken cancellationToken)
	{
		if (transaction.Connection is { } transactionConnection)
		{
			return await transactionConnection.QuerySingleOrDefaultAsync<SessionModel>(
				new CommandDefinition(sql, parameters, transaction.Transaction, cancellationToken: cancellationToken));
		}

		await using NpgsqlConnection databaseConnection = dataSource.CreateConnection();
		return await databaseConnection.QuerySingleOrDefaultAsync<SessionModel>(
			new CommandDefinition(sql, parameters, cancellationToken: cancellationToken));
	}

	private async Task<Session?> GetByModelOrRemoveExpiredAsync(
		SessionModel model,
		CancellationToken cancellationToken)
	{
		if (model.ExpiresAt > DateTimeOffset.UtcNow)
		{
			return SessionMapper.ToDomain(model);
		}

		await DeleteExpiredSessionAsync(model.Id, cancellationToken);
		return null;
	}

	private async Task DeleteExpiredSessionAsync(Guid id, CancellationToken cancellationToken)
	{
		await DeleteAsync(new SessionId(id), cancellationToken);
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

	private Task StoreCacheAfterCommitAsync(SessionModel model, CancellationToken cancellationToken)
	{
		if (transaction.Transaction is null)
		{
			return sessionCache.StoreAsync(model, cancellationToken);
		}

		transaction.RegisterPostCommit(() => sessionCache.StoreAsync(model, CancellationToken.None));
		return Task.CompletedTask;
	}

	private Task RemoveCacheAfterCommitAsync(Guid id, CancellationToken cancellationToken)
	{
		if (transaction.Transaction is null)
		{
			return sessionCache.RemoveByIdAsync(id, cancellationToken);
		}

		transaction.RegisterPostCommit(() => sessionCache.RemoveByIdAsync(id, CancellationToken.None));
		return Task.CompletedTask;
	}
}
