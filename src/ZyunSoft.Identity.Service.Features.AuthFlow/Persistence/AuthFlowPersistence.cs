using Dapper;

using Npgsql;

using ZyunSoft.Identity.Service.Features.AuthFlow.Exceptions;
using ZyunSoft.Identity.Service.Platform.Database.PostgreSql;

namespace ZyunSoft.Identity.Service.Features.AuthFlow.Persistence;

/// <summary>PostgreSQL-джерело істини для auth flow з Redis cache-aside.</summary>
internal sealed class AuthFlowPersistence(
	NpgsqlDataSource dataSource,
	AuthFlowCache cache,
	PostgreSqlTransaction postgreSqlTransaction) : AuthFlowRepository
{
	private const string SelectByIdSql = """
		SELECT
			id AS Id,
			project_id AS ProjectId,
			ip_address AS IpAddress,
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
			id, project_id, ip_address, secret, created_at, expires_at, step_type, step_data
		)
		VALUES (
			@Id, @ProjectId, @IpAddress, @Secret, @CreatedAt, @ExpiresAt, @StepType, @StepData
		)
		ON CONFLICT (id) DO UPDATE SET
			project_id = EXCLUDED.project_id,
			ip_address = EXCLUDED.ip_address,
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
			ip_address AS IpAddress,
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
			await DeleteAsync(id, cancellationToken);
			return null;
		}

		await StoreCacheAsync(model, cancellationToken);
		return AuthFlowMapper.ToDomain(model);
	}

	public override async Task<AuthFlow?> FindByIdForUpdateAsync(AuthFlowId id, CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(id);
		if (postgreSqlTransaction.Transaction is null)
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

	private async Task<AuthFlowDataModel?> QueryAsync(string sql, Guid id, CancellationToken cancellationToken)
	{
		if (postgreSqlTransaction.Connection is { } transactionConnection)
		{
			return await transactionConnection.QuerySingleOrDefaultAsync<AuthFlowDataModel>(
				new CommandDefinition(sql, new { Id = id }, postgreSqlTransaction.Transaction, cancellationToken: cancellationToken));
		}

		await using NpgsqlConnection databaseConnection = dataSource.CreateConnection();
		return await databaseConnection.QuerySingleOrDefaultAsync<AuthFlowDataModel>(
			new CommandDefinition(sql, new { Id = id }, cancellationToken: cancellationToken));
	}

	private async Task ExecuteAsync(string sql, object parameters, CancellationToken cancellationToken)
	{
		if (postgreSqlTransaction.Connection is { } transactionConnection)
		{
			_ = await transactionConnection.ExecuteAsync(
				new CommandDefinition(sql, parameters, postgreSqlTransaction.Transaction, cancellationToken: cancellationToken));
			return;
		}

		await using NpgsqlConnection databaseConnection = dataSource.CreateConnection();
		_ = await databaseConnection.ExecuteAsync(new CommandDefinition(sql, parameters, cancellationToken: cancellationToken));
	}

	private Task StoreCacheAfterCommitAsync(AuthFlowModel model, CancellationToken cancellationToken)
	{
		if (postgreSqlTransaction.Transaction is null)
		{
			return StoreCacheAsync(model, cancellationToken);
		}

		postgreSqlTransaction.RegisterPostCommit(() => StoreCacheAsync(model, CancellationToken.None));
		return Task.CompletedTask;
	}

	private Task RemoveCacheAfterCommitAsync(Guid id, CancellationToken cancellationToken)
	{
		if (postgreSqlTransaction.Transaction is null)
		{
			return cache.RemoveByIdAsync(id, cancellationToken);
		}

		postgreSqlTransaction.RegisterPostCommit(() => cache.RemoveByIdAsync(id, CancellationToken.None));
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
