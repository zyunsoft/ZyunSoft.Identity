using Dapper;

using Npgsql;

using ZyunSoft.Identity.Service.Domain.Session;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.SessionId;

namespace ZyunSoft.Identity.Service.Infrastructure.Persistence.Sessions;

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
			fingerprint AS Fingerprint,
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
			fingerprint,
			created_at,
			expires_at
		)
		VALUES (
			@Id,
			@UserId,
			@ProjectId,
			@Provider,
			@Fingerprint,
			@CreatedAt,
			@ExpiresAt
		)
		ON CONFLICT (id) DO UPDATE SET
			user_id = EXCLUDED.user_id,
			project_id = EXCLUDED.project_id,
			provider = EXCLUDED.provider,
			fingerprint = EXCLUDED.fingerprint,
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

	private async Task<SessionModel?> LoadSessionModelAsync(
		string sql,
		object parameters,
		CancellationToken cancellationToken)
	{
		await using NpgsqlConnection connection = dataSource.CreateConnection();
		SessionModel? model = await connection.QuerySingleOrDefaultAsync(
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
		await sessionCache.RemoveByIdAsync(id, cancellationToken);

		await using NpgsqlConnection connection = dataSource.CreateConnection();
		_ = await connection.ExecuteAsync(
			new CommandDefinition(DeleteByIdSql, new { Id = id }, cancellationToken: cancellationToken));
	}
}
