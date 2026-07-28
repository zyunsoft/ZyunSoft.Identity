using Dapper;

using Npgsql;

using ZyunSoft.Identity.Service.Features.Session.Delivery;
using ZyunSoft.Identity.Service.Platform.Database.PostgreSql;
using ZyunSoft.Identity.Service.SharedKernel.Pagination;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;

namespace ZyunSoft.Identity.Service.Features.Session.Persistence;

/// <summary>
/// Persistence-реалізація для сесій.
/// </summary>
internal sealed class SessionPersistence(
	NpgsqlDataSource dataSource,
	SessionCache sessionCache,
	SessionTerminationDeliveryRepository terminationDeliveryRepository,
	PostgreSqlTransaction transaction) : SessionRepository
{
	private const string SelectByIdSql = """
		SELECT
			id AS Id,
			user_id AS UserId,
			project_id AS ProjectId,
			provider AS Provider,
			ip_address AS IpAddress,
			secret_hash AS SecretHash,
			created_at AS CreatedAt,
			last_renewed_at AS LastRenewedAt,
			expires_at AS ExpiresAt
		FROM sessions
		WHERE id = @Id;
		""";

	private const string SelectActiveByUserIdSql = """
		SELECT
			id AS Id,
			user_id AS UserId,
			project_id AS ProjectId,
			provider AS Provider,
			ip_address AS IpAddress,
			secret_hash AS SecretHash,
			created_at AS CreatedAt,
			last_renewed_at AS LastRenewedAt,
			expires_at AS ExpiresAt
		FROM sessions
		WHERE user_id = @UserId
			AND expires_at > @Now
		ORDER BY project_id, last_renewed_at DESC;
		""";

	private const string SelectByUserIdSql = """
		SELECT
			id AS Id,
			user_id AS UserId,
			project_id AS ProjectId,
			provider AS Provider,
			ip_address AS IpAddress,
			secret_hash AS SecretHash,
			created_at AS CreatedAt,
			last_renewed_at AS LastRenewedAt,
			expires_at AS ExpiresAt
		FROM sessions
		WHERE user_id = @UserId
		ORDER BY project_id, last_renewed_at DESC;
		""";

	private const string SelectActivePageByUserAndProjectSql = """
		SELECT
			id AS Id,
			user_id AS UserId,
			project_id AS ProjectId,
			provider AS Provider,
			ip_address AS IpAddress,
			secret_hash AS SecretHash,
			created_at AS CreatedAt,
			last_renewed_at AS LastRenewedAt,
			expires_at AS ExpiresAt
		FROM sessions
		WHERE user_id = @UserId
			AND project_id = @ProjectId
			AND expires_at > @Now
			AND (@Cursor IS NULL OR id < @Cursor)
		ORDER BY id DESC
		LIMIT @Limit;
		""";

	private const string SelectPreviousActivePageByUserAndProjectSql = """
		SELECT
			id AS Id,
			user_id AS UserId,
			project_id AS ProjectId,
			provider AS Provider,
			ip_address AS IpAddress,
			secret_hash AS SecretHash,
			created_at AS CreatedAt,
			last_renewed_at AS LastRenewedAt,
			expires_at AS ExpiresAt
		FROM sessions
		WHERE user_id = @UserId
			AND project_id = @ProjectId
			AND expires_at > @Now
			AND id > @Cursor
		ORDER BY id ASC
		LIMIT @Limit;
		""";

	private const string CountActiveUsersByProjectIdsSql = """
		SELECT
			project_id AS ProjectId,
			COUNT(DISTINCT user_id) AS ActiveUserCount
		FROM sessions
		WHERE project_id = ANY(@ProjectIds)
			AND expires_at > @Now
		GROUP BY project_id;
		""";

	private const string HasActiveForUserAndProjectSql = """
		SELECT EXISTS (
			SELECT 1
			FROM sessions
			WHERE user_id = @UserId
				AND project_id = @ProjectId
				AND expires_at > @Now
		);
		""";

	private const string SelectExistingActiveIdsByProjectIdSql = """
		SELECT id
		FROM sessions
		WHERE project_id = @ProjectId
			AND id = ANY(@Ids)
			AND expires_at > @Now;
		""";

	private const string InsertSql = """
		INSERT INTO sessions (
			id,
			user_id,
			project_id,
			provider,
			ip_address,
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
			@IpAddress,
			@SecretHash,
			@CreatedAt,
			@LastRenewedAt,
			@ExpiresAt
		)
		ON CONFLICT (id) DO UPDATE SET
			user_id = EXCLUDED.user_id,
			project_id = EXCLUDED.project_id,
			provider = EXCLUDED.provider,
			ip_address = EXCLUDED.ip_address,
			secret_hash = EXCLUDED.secret_hash,
			last_renewed_at = EXCLUDED.last_renewed_at,
			expires_at = EXCLUDED.expires_at;
		""";

	private const string DeleteByIdSql = """
		DELETE FROM sessions
		WHERE id = @Id;
		""";

	private const string SelectExpiredSql = """
		SELECT
			id AS Id, user_id AS UserId, project_id AS ProjectId, provider AS Provider,
			ip_address AS IpAddress, secret_hash AS SecretHash, created_at AS CreatedAt,
			last_renewed_at AS LastRenewedAt, expires_at AS ExpiresAt
		FROM sessions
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
	public override async Task<IReadOnlyCollection<Session>> FindActiveByUserIdAsync(
		UserId userId,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(userId);

		IReadOnlyCollection<SessionModel> models = await LoadSessionModelsAsync(
			SelectActiveByUserIdSql,
			new { UserId = userId.Value, Now = DateTimeOffset.UtcNow.UtcDateTime },
			cancellationToken);
		return [.. models.Select(SessionMapper.ToDomain)];
	}

	/// <inheritdoc />
	public override async Task<CursorPage<Session, Guid>> FindActivePageByUserAndProjectAsync(
		UserId userId,
		ProjectId projectId,
		Guid? cursor,
		bool previous,
		int pageSize,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(userId);
		ArgumentNullException.ThrowIfNull(projectId);
		ArgumentOutOfRangeException.ThrowIfLessThan(pageSize, 1);
		if (previous && cursor is null)
		{
			return new CursorPage<Session, Guid>([], null, null);
		}

		IReadOnlyCollection<SessionModel> models = await LoadSessionModelsAsync(
			previous ? SelectPreviousActivePageByUserAndProjectSql : SelectActivePageByUserAndProjectSql,
			new
			{
				UserId = userId.Value,
				ProjectId = projectId.Value,
				Cursor = cursor,
				Now = DateTimeOffset.UtcNow.UtcDateTime,
				Limit = pageSize + 1
			},
			cancellationToken);

		var hasAdjacentPage = models.Count > pageSize;
		SessionModel[] pageModels = [.. models.Take(pageSize)];
		if (previous)
		{
			Array.Reverse(pageModels);
		}

		Session[] sessions = [.. pageModels.Select(SessionMapper.ToDomain)];
		Guid? nextCursor = previous || !hasAdjacentPage || sessions.Length == 0 ? null : sessions[^1].Id.Value;
		Guid? previousCursor = previous
			? hasAdjacentPage && sessions.Length > 0 ? sessions[0].Id.Value : null
			: cursor is null || sessions.Length == 0 ? null : sessions[0].Id.Value;
		return new CursorPage<Session, Guid>(sessions, nextCursor, previousCursor);
	}

	/// <inheritdoc />
	public override async Task<IReadOnlyCollection<Session>> FindByUserIdAsync(
		UserId userId,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(userId);

		IReadOnlyCollection<SessionModel> models = await LoadSessionModelsAsync(
			SelectByUserIdSql,
			new { UserId = userId.Value },
			cancellationToken);
		return [.. models.Select(SessionMapper.ToDomain)];
	}

	/// <inheritdoc />
	public override async Task<bool> HasActiveForUserAndProjectAsync(
		UserId userId,
		ProjectId projectId,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(userId);
		ArgumentNullException.ThrowIfNull(projectId);

		await using NpgsqlConnection connection = await dataSource.OpenConnectionAsync(cancellationToken);
		return await connection.QuerySingleAsync<bool>(
			new CommandDefinition(
				HasActiveForUserAndProjectSql,
				new { UserId = userId.Value, ProjectId = projectId.Value, Now = DateTimeOffset.UtcNow.UtcDateTime },
				cancellationToken: cancellationToken));
	}

	/// <inheritdoc />
	public override async Task<IReadOnlySet<SessionId>> FindExistingActiveIdsByProjectIdAsync(
		IReadOnlyCollection<SessionId> ids,
		ProjectId projectId,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(ids);
		ArgumentNullException.ThrowIfNull(projectId);
		if (ids.Count == 0)
		{
			return new HashSet<SessionId>();
		}

		var parameters = new
		{
			Ids = ids.Select(id => id.Value).Distinct().ToArray(),
			ProjectId = projectId.Value,
			Now = DateTimeOffset.UtcNow.UtcDateTime
		};
		IEnumerable<Guid> existingIds;
		if (transaction.Connection is { } transactionConnection)
		{
			existingIds = await transactionConnection.QueryAsync<Guid>(
				new CommandDefinition(
					SelectExistingActiveIdsByProjectIdSql,
					parameters,
					transaction.Transaction,
					cancellationToken: cancellationToken));
		}
		else
		{
			await using NpgsqlConnection connection = dataSource.CreateConnection();
			existingIds = await connection.QueryAsync<Guid>(
				new CommandDefinition(SelectExistingActiveIdsByProjectIdSql, parameters, cancellationToken: cancellationToken));
		}

		return existingIds.Select(id => new SessionId(id)).ToHashSet();
	}

	/// <inheritdoc />
	public override async Task<IReadOnlyDictionary<ProjectId, int>> CountActiveUsersByProjectIdsAsync(
		IReadOnlyCollection<ProjectId> projectIds,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(projectIds);
		if (projectIds.Count == 0)
		{
			return new Dictionary<ProjectId, int>();
		}

		IReadOnlyCollection<SessionProjectUserCountModel> counts = await LoadSessionProjectUserCountsAsync(
			CountActiveUsersByProjectIdsSql,
			new { ProjectIds = projectIds.Select(projectId => projectId.Value).ToArray(), Now = DateTimeOffset.UtcNow.UtcDateTime },
			cancellationToken);
		return counts.ToDictionary(count => new ProjectId(count.ProjectId), count => count.ActiveUserCount);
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

		_ = await transaction.ExecuteAsync(async token =>
		{
			SessionModel? model = await LoadSessionModelAsync(SelectByIdSql, new { Id = id.Value }, token);
			if (model is null)
			{
				return false;
			}

			DateTimeOffset now = DateTimeOffset.UtcNow;
			await terminationDeliveryRepository.EnqueueAsync(
				new SessionTerminationDelivery(
					Guid.NewGuid(),
					id,
					new ProjectId(model.ProjectId),
					0,
					now,
					now.AddDays(7),
					null),
				token);
			await ExecuteAsync(DeleteByIdSql, new { Id = id.Value }, token);
			await RemoveCacheAfterCommitAsync(id.Value, token);
			return true;
		}, cancellationToken);
	}

	/// <inheritdoc />
	public override async Task DeleteExpiredAsync(DateTimeOffset now, CancellationToken cancellationToken = default)
	{
		IReadOnlyCollection<SessionModel> models = await LoadSessionModelsAsync(
			SelectExpiredSql,
			new { Now = now.UtcDateTime },
			cancellationToken);
		foreach (SessionModel model in models)
		{
			await DeleteAsync(new SessionId(model.Id), cancellationToken);
		}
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

	private async Task<IReadOnlyCollection<SessionModel>> LoadSessionModelsAsync(
		string sql,
		object parameters,
		CancellationToken cancellationToken)
	{
		if (transaction.Connection is { } transactionConnection)
		{
			IEnumerable<SessionModel> transactionModels = await transactionConnection.QueryAsync<SessionModel>(
				new CommandDefinition(sql, parameters, transaction.Transaction, cancellationToken: cancellationToken));
			return transactionModels.AsList();
		}

		await using NpgsqlConnection databaseConnection = dataSource.CreateConnection();
		IEnumerable<SessionModel> models = await databaseConnection.QueryAsync<SessionModel>(
			new CommandDefinition(sql, parameters, cancellationToken: cancellationToken));
		return models.AsList();
	}

	private async Task<IReadOnlyCollection<SessionProjectUserCountModel>> LoadSessionProjectUserCountsAsync(
		string sql,
		object parameters,
		CancellationToken cancellationToken)
	{
		if (transaction.Connection is { } transactionConnection)
		{
			IEnumerable<SessionProjectUserCountModel> transactionCounts = await transactionConnection
				.QueryAsync<SessionProjectUserCountModel>(
					new CommandDefinition(sql, parameters, transaction.Transaction, cancellationToken: cancellationToken));
			return transactionCounts.AsList();
		}

		await using NpgsqlConnection databaseConnection = dataSource.CreateConnection();
		IEnumerable<SessionProjectUserCountModel> counts = await databaseConnection.QueryAsync<SessionProjectUserCountModel>(
			new CommandDefinition(sql, parameters, cancellationToken: cancellationToken));
		return counts.AsList();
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

/// <summary>
/// Результат підрахунку активних користувачів проєкта.
/// </summary>
internal sealed record SessionProjectUserCountModel
{
	/// <summary>
	/// Ідентифікатор проєкта.
	/// </summary>
	public long ProjectId { get; init; }

	/// <summary>
	/// Кількість унікальних користувачів з активними сесіями.
	/// </summary>
	public int ActiveUserCount { get; init; }
}
