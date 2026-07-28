using Dapper;

using Npgsql;

using ZyunSoft.Identity.Service.Features.AuthFlow.Exceptions;
using ZyunSoft.Identity.Service.Platform.Database.PostgreSql;
using ZyunSoft.Identity.Service.SharedKernel.Pagination;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;

namespace ZyunSoft.Identity.Service.Features.AuthFlow.Persistence;

/// <summary>PostgreSQL-джерело істини для auth flow з Redis cache-aside.</summary>
internal sealed class AuthFlowPersistence(
	NpgsqlDataSource dataSource,
	AuthFlowCache cache,
	PostgreSqlTransaction transaction) : AuthFlowRepository
{
	private const string SelectByIdSql = """
		SELECT
			id AS Id,
			project_id AS ProjectId,
			target_user_id AS TargetUserId,
			ip_address AS IpAddress,
			state AS State,
			secret AS Secret,
			created_at AS CreatedAt,
			expires_at AS ExpiresAt,
			step_type AS StepType,
			step_data AS StepData
		FROM auth_flows
		WHERE id = @Id;
		""";

	private const string UpsertSql = """
		INSERT INTO auth_flows (
			id, project_id, target_user_id, ip_address, state, secret, created_at, expires_at, step_type, step_data
		)
		VALUES (
			@Id, @ProjectId, @TargetUserId, @IpAddress, @State, @Secret, @CreatedAt, @ExpiresAt, @StepType, @StepData
		)
		ON CONFLICT (id) DO UPDATE SET
			project_id = EXCLUDED.project_id,
			target_user_id = COALESCE(EXCLUDED.target_user_id, auth_flows.target_user_id),
			ip_address = EXCLUDED.ip_address,
			state = EXCLUDED.state,
			secret = EXCLUDED.secret,
			created_at = EXCLUDED.created_at,
			expires_at = EXCLUDED.expires_at,
			step_type = EXCLUDED.step_type,
			step_data = EXCLUDED.step_data;
		""";

	private const string SelectByIdForUpdateSql = """
		SELECT
			id AS Id,
			project_id AS ProjectId,
			target_user_id AS TargetUserId,
			ip_address AS IpAddress,
			state AS State,
			secret AS Secret,
			created_at AS CreatedAt,
			expires_at AS ExpiresAt,
			step_type AS StepType,
			step_data AS StepData
		FROM auth_flows
		WHERE id = @Id
		FOR UPDATE;
		""";

	public override async Task<AuthFlow?> FindByIdAsync(AuthFlowId id, CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(id);
		AuthFlowModel? cachedModel = await cache.FindByIdAsync(id.Value, cancellationToken);
		if (cachedModel is not null)
		{
			if (cachedModel.ExpiresAt <= DateTimeOffset.UtcNow)
			{
				await RemoveCacheAfterCommitAsync(id.Value, cancellationToken);
				return null;
			}

			return AuthFlowMapper.ToDomain(cachedModel);
		}

		AuthFlowDataModel? dataModel = await QueryAsync(SelectByIdSql, id.Value, cancellationToken);
		if (dataModel is null)
		{
			return null;
		}

		AuthFlowModel model = AuthFlowPersistenceMapper.ToModel(dataModel);
		if (model.ExpiresAt <= DateTimeOffset.UtcNow)
		{
			await RemoveCacheAfterCommitAsync(id.Value, cancellationToken);
			return null;
		}

		await StoreCacheAsync(model, cancellationToken);
		return AuthFlowMapper.ToDomain(model);
	}

	public override async Task<AuthFlow?> FindByIdForUpdateAsync(AuthFlowId id, CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(id);
		if (transaction.Transaction is null)
		{
			throw new InvalidOperationException("Блокування AuthFlow потребує PostgreSQL-транзакції.");
		}

		AuthFlowDataModel? dataModel = await QueryAsync(SelectByIdForUpdateSql, id.Value, cancellationToken);
		if (dataModel is null)
		{
			return null;
		}

		AuthFlowModel model = AuthFlowPersistenceMapper.ToModel(dataModel);
		return model.ExpiresAt > DateTimeOffset.UtcNow ? AuthFlowMapper.ToDomain(model) : null;
	}

	public override async Task SaveAsync(AuthFlow flow, CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(flow);
		if (flow.ExpiresAt <= DateTimeOffset.UtcNow)
		{
			throw new AuthFlowExpiredException();
		}

		AuthFlowModel model = AuthFlowMapper.ToModel(flow);
		AuthFlowDataModel dataModel = AuthFlowPersistenceMapper.ToDataModel(model);
		await ExecuteAsync(UpsertSql, dataModel, cancellationToken);
		await StoreCacheAfterCommitAsync(model, cancellationToken);
	}

	public override async Task DeleteAsync(AuthFlowId id, CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(id);
		await ExecuteAsync("DELETE FROM auth_flows WHERE id = @Id;", new { Id = id.Value }, cancellationToken);
		await RemoveCacheAfterCommitAsync(id.Value, cancellationToken);
	}

	public override async Task DeleteExpiredAsync(DateTimeOffset now, CancellationToken cancellationToken = default)
	{
		await ExecuteAsync("DELETE FROM auth_flows WHERE expires_at <= @Now;", new { Now = now.UtcDateTime }, cancellationToken);
	}

	public override async Task<IReadOnlyCollection<AuthFlow>> GetExpiredAsync(DateTimeOffset now, CancellationToken cancellationToken = default)
	{
		const string sql = """
			SELECT id AS Id, project_id AS ProjectId, target_user_id AS TargetUserId,
				ip_address AS IpAddress, state AS State, secret AS Secret, created_at AS CreatedAt,
				expires_at AS ExpiresAt, step_type AS StepType, step_data AS StepData
			FROM auth_flows
			WHERE expires_at <= @Now;
			""";
		await using NpgsqlConnection connection = dataSource.CreateConnection();
		IEnumerable<AuthFlowDataModel> models = await connection.QueryAsync<AuthFlowDataModel>(
			new CommandDefinition(sql, new { Now = now.UtcDateTime }, cancellationToken: cancellationToken));
		return [.. models.Select(AuthFlowPersistenceMapper.ToModel).Select(AuthFlowMapper.ToDomain)];
	}

	public override async Task<IReadOnlyCollection<AuthFlow>> GetUserApprovalAsync(
		UserId userId,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(userId);
		const string sql = """
			SELECT id AS Id, project_id AS ProjectId, target_user_id AS TargetUserId,
				ip_address AS IpAddress, state AS State, secret AS Secret, created_at AS CreatedAt,
				expires_at AS ExpiresAt, step_type AS StepType, step_data AS StepData
			FROM auth_flows
			WHERE target_user_id = @UserId
				AND step_type NOT IN ('project_confirmation_pending', 'project_confirmation_completed', 'expired')
				AND expires_at > @Now
			ORDER BY created_at DESC;
			""";

		IEnumerable<AuthFlowDataModel> models;
		var parameters = new { UserId = userId.Value, Now = DateTimeOffset.UtcNow.UtcDateTime };
		if (transaction.Connection is { } transactionConnection)
		{
			models = await transactionConnection.QueryAsync<AuthFlowDataModel>(
				new CommandDefinition(sql, parameters, transaction.Transaction, cancellationToken: cancellationToken));
		}
		else
		{
			await using NpgsqlConnection connection = dataSource.CreateConnection();
			models = await connection.QueryAsync<AuthFlowDataModel>(
				new CommandDefinition(sql, parameters, cancellationToken: cancellationToken));
		}

		return [.. models
			.Select(AuthFlowPersistenceMapper.ToModel)
			.Select(AuthFlowMapper.ToDomain)];
	}

	/// <inheritdoc />
	public override async Task<CursorPage<AuthFlow, Guid>> GetUserApprovalPageAsync(
		UserId userId,
		Guid? cursor,
		bool previous,
		int pageSize,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(userId);
		ArgumentOutOfRangeException.ThrowIfLessThan(pageSize, 1);
		if (previous && cursor is null)
		{
			return new CursorPage<AuthFlow, Guid>([], null, null);
		}

		var comparison = previous ? ">" : "<";
		var order = previous ? "ASC" : "DESC";
		var sql = $"""
			SELECT id AS Id, project_id AS ProjectId, target_user_id AS TargetUserId,
				ip_address AS IpAddress, state AS State, secret AS Secret, created_at AS CreatedAt,
				expires_at AS ExpiresAt, step_type AS StepType, step_data AS StepData
			FROM auth_flows
			WHERE target_user_id = @UserId
				AND step_type NOT IN ('project_confirmation_pending', 'project_confirmation_completed', 'expired')
				AND expires_at > @Now
				AND (@Cursor IS NULL OR id {comparison} @Cursor)
			ORDER BY id {order}
			LIMIT @Limit;
			""";
		var parameters = new
		{
			UserId = userId.Value,
			Cursor = cursor,
			Now = DateTimeOffset.UtcNow.UtcDateTime,
			Limit = pageSize + 1
		};
		IEnumerable<AuthFlowDataModel> models;
		if (transaction.Connection is { } transactionConnection)
		{
			models = await transactionConnection.QueryAsync<AuthFlowDataModel>(
				new CommandDefinition(sql, parameters, transaction.Transaction, cancellationToken: cancellationToken));
		}
		else
		{
			await using NpgsqlConnection connection = dataSource.CreateConnection();
			models = await connection.QueryAsync<AuthFlowDataModel>(
				new CommandDefinition(sql, parameters, cancellationToken: cancellationToken));
		}

		AuthFlow[] flows = [.. models
			.Take(pageSize)
			.Select(AuthFlowPersistenceMapper.ToModel)
			.Select(AuthFlowMapper.ToDomain)];
		var hasAdjacentPage = models.Skip(pageSize).Any();
		if (previous)
		{
			Array.Reverse(flows);
		}

		Guid? nextCursor = previous || !hasAdjacentPage || flows.Length == 0 ? null : flows[^1].Id.Value;
		Guid? previousCursor = previous
			? hasAdjacentPage && flows.Length > 0 ? flows[0].Id.Value : null
			: cursor is null || flows.Length == 0 ? null : flows[0].Id.Value;
		return new CursorPage<AuthFlow, Guid>(flows, nextCursor, previousCursor);
	}

	public override async Task<AuthFlow?> FindUserApprovalAsync(
		ProjectId projectId,
		UserId userId,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(projectId);
		ArgumentNullException.ThrowIfNull(userId);
		const string sql = """
			SELECT id AS Id, project_id AS ProjectId, target_user_id AS TargetUserId,
				ip_address AS IpAddress, state AS State, secret AS Secret, created_at AS CreatedAt,
				expires_at AS ExpiresAt, step_type AS StepType, step_data AS StepData
			FROM auth_flows
			WHERE project_id = @ProjectId
				AND target_user_id = @UserId
				AND step_type NOT IN ('project_confirmation_pending', 'project_confirmation_completed', 'expired')
				AND expires_at > @Now
			LIMIT 1;
			""";

		var parameters = new
		{
			ProjectId = projectId.Value,
			UserId = userId.Value,
			Now = DateTimeOffset.UtcNow.UtcDateTime
		};
		AuthFlowDataModel? dataModel;
		if (transaction.Connection is { } transactionConnection)
		{
			dataModel = await transactionConnection.QuerySingleOrDefaultAsync<AuthFlowDataModel>(
				new CommandDefinition(sql, parameters, transaction.Transaction, cancellationToken: cancellationToken));
		}
		else
		{
			await using NpgsqlConnection connection = dataSource.CreateConnection();
			dataModel = await connection.QuerySingleOrDefaultAsync<AuthFlowDataModel>(
				new CommandDefinition(sql, parameters, cancellationToken: cancellationToken));
		}

		return dataModel is null ? null : AuthFlowMapper.ToDomain(AuthFlowPersistenceMapper.ToModel(dataModel));
	}

	private async Task<AuthFlowDataModel?> QueryAsync(string sql, Guid id, CancellationToken cancellationToken)
	{
		if (transaction.Connection is { } transactionConnection)
		{
			return await transactionConnection.QuerySingleOrDefaultAsync<AuthFlowDataModel>(
				new CommandDefinition(sql, new { Id = id }, transaction.Transaction, cancellationToken: cancellationToken));
		}

		await using NpgsqlConnection databaseConnection = dataSource.CreateConnection();
		return await databaseConnection.QuerySingleOrDefaultAsync<AuthFlowDataModel>(
			new CommandDefinition(sql, new { Id = id }, cancellationToken: cancellationToken));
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

	private Task StoreCacheAfterCommitAsync(AuthFlowModel model, CancellationToken cancellationToken)
	{
		if (transaction.Transaction is null)
		{
			return StoreCacheAsync(model, cancellationToken);
		}

		transaction.RegisterPostCommit(() => StoreCacheAsync(model, CancellationToken.None));
		return Task.CompletedTask;
	}

	private Task RemoveCacheAfterCommitAsync(Guid id, CancellationToken cancellationToken)
	{
		if (transaction.Transaction is null)
		{
			return cache.RemoveByIdAsync(id, cancellationToken);
		}

		transaction.RegisterPostCommit(() => cache.RemoveByIdAsync(id, CancellationToken.None));
		return Task.CompletedTask;
	}

	private async Task StoreCacheAsync(AuthFlowModel model, CancellationToken cancellationToken)
	{
		TimeSpan timeToLive = model.ExpiresAt - DateTimeOffset.UtcNow;
		if (timeToLive > TimeSpan.Zero)
		{
			await cache.StoreAsync(model, timeToLive, cancellationToken);
		}
	}
}
