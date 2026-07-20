using Dapper;

using Npgsql;

namespace ZyunSoft.Identity.Service.Features.Session.Persistence;

/// <summary>
/// Persistence-реалізація для сесій.
/// </summary>
internal sealed class SessionPersistence(
	NpgsqlDataSource dataSource,
	SessionCache sessionCache) : SessionRepository
{
	private const string SelectByIdSql = """
		SELECT
			id AS Id,
			user_id AS UserId,
			project_id AS ProjectId,
			provider AS Provider,
			secret_hash AS SecretHash,
			created_at AS CreatedAt,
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
			expires_at
		)
		VALUES (
			@Id,
			@UserId,
			@ProjectId,
			@Provider,
			@SecretHash,
			@CreatedAt,
			@ExpiresAt
		)
		ON CONFLICT (id) DO UPDATE SET
			user_id = EXCLUDED.user_id,
			project_id = EXCLUDED.project_id,
			provider = EXCLUDED.provider,
			secret_hash = EXCLUDED.secret_hash,
			expires_at = EXCLUDED.expires_at;
		""";

	private const string DeleteByIdSql = """
		DELETE FROM sessions
		WHERE id = @Id;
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

		await using NpgsqlConnection connection = dataSource.CreateConnection();

		_ = await connection.ExecuteAsync(
			new CommandDefinition(InsertSql, model, cancellationToken: cancellationToken));

		await sessionCache.StoreAsync(model, cancellationToken);
		return actualId;
	}

	/// <inheritdoc />
	public override async Task DeleteAsync(SessionId id, CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(id);

		await sessionCache.RemoveByIdAsync(id.Value, cancellationToken);

		await using NpgsqlConnection connection = dataSource.CreateConnection();
		_ = await connection.ExecuteAsync(
			new CommandDefinition(DeleteByIdSql, new { Id = id.Value }, cancellationToken: cancellationToken));
	}

	private async Task<SessionModel?> LoadSessionModelAsync(
		string sql,
		object parameters,
		CancellationToken cancellationToken)
	{
		await using NpgsqlConnection connection = dataSource.CreateConnection();
		SessionModel? model = await connection.QuerySingleOrDefaultAsync<SessionModel>(
			new CommandDefinition(sql, parameters, cancellationToken: cancellationToken));

		return model;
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
}
