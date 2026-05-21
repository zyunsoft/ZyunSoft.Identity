using Dapper;

using Npgsql;

using ZyunSoft.Identity.Service.Domain.Session;
using ZyunSoft.Identity.Service.Domain.Session.Exceptions;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.ExternalId;
using ZyunSoft.Identity.Service.Infrastructure.Data.Shared;

namespace ZyunSoft.Identity.Service.Infrastructure.Data.Tables.Sessions;

/// <summary>
/// Persistence-реалізація для сесій.
/// </summary>
internal sealed class SessionPersistence(
	DatabaseConnectionFactory connectionFactory,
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
	public override async Task<SessionAggregate> GetByIdAsync(SessionIdVO id)
	{
		ArgumentNullException.ThrowIfNull(id);

		SessionModel? cachedModel = await sessionCache.FindByIdAsync(id.Value);
		if (cachedModel is not null)
		{
			return await GetByModelOrRemoveExpiredAsync(cachedModel);
		}

		SessionModel model = await LoadSessionModelAsync(SelectByIdSql, new { Id = id.Value }, throwIfNotFound: true)
			?? throw new SessionNotFoundException();
		return await GetByModelOrRemoveExpiredAsync(model);
	}

	/// <inheritdoc />
	public override async Task SaveAsync(SessionAggregate session)
	{
		ArgumentNullException.ThrowIfNull(session);

		SessionModel model = SessionMapper.ToModel(session);
		SessionModel? storedModel = await sessionCache.FindByIdAsync(model.Id) ?? await LoadSessionModelAsync(SelectByIdSql, new { model.Id }, throwIfNotFound: false);
		if (storedModel is not null && AreEqual(storedModel, model))
		{
			return;
		}

		await using NpgsqlConnection connection = connectionFactory.CreateConnection();

		_ = await connection.ExecuteAsync(
			InsertSql,
			model);

		await sessionCache.StoreAsync(model);
	}

	private async Task<SessionModel?> LoadSessionModelAsync(
		string sql,
		object parameters,
		bool throwIfNotFound)
	{
		await using NpgsqlConnection connection = connectionFactory.CreateConnection();
		SessionModel? model = await connection.QuerySingleOrDefaultAsync<SessionModel>(sql, parameters);
		if (model is null && throwIfNotFound)
		{
			throw new SessionNotFoundException();
		}

		return model;
	}

	private async Task<SessionAggregate> GetByModelOrRemoveExpiredAsync(SessionModel model)
	{
		if (model.ExpiresAt > DateTimeOffset.UtcNow)
		{
			return SessionMapper.ToDomain(model);
		}

		await DeleteExpiredSessionAsync(model.Id);
		throw new SessionNotFoundException();
	}

	private async Task DeleteExpiredSessionAsync(Guid id)
	{
		await sessionCache.RemoveByIdAsync(id);

		await using NpgsqlConnection connection = connectionFactory.CreateConnection();
		_ = await connection.ExecuteAsync(DeleteByIdSql, new { Id = id });
	}

	private static bool AreEqual(SessionModel left, SessionModel right)
	{
		return left == right;
	}
}
