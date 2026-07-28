using Dapper;

using Npgsql;

using ZyunSoft.Identity.Service.Platform.Database.PostgreSql;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;

namespace ZyunSoft.Identity.Service.Features.Session.ProjectAccess.Persistence;

internal sealed class UserProjectAccessPersistence(
	NpgsqlDataSource dataSource,
	PostgreSqlTransaction transaction) : UserProjectAccessRepository
{
	public override Task RecordAsync(
		UserId userId,
		ProjectId projectId,
		DateTimeOffset authenticatedAt,
		CancellationToken cancellationToken = default)
	{
		const string sql = """
			INSERT INTO user_project_accesses (user_id, project_id, last_authenticated_at)
			VALUES (@UserId, @ProjectId, @AuthenticatedAt)
			ON CONFLICT (user_id, project_id)
			DO UPDATE SET last_authenticated_at = EXCLUDED.last_authenticated_at;
			""";
		return ExecuteAsync(sql, new { UserId = userId.Value, ProjectId = projectId.Value, AuthenticatedAt = authenticatedAt.UtcDateTime }, cancellationToken);
	}

	public override async Task<IReadOnlyCollection<ProjectId>> FindProjectIdsByUserIdAsync(
		UserId userId,
		CancellationToken cancellationToken = default)
	{
		const string sql = "SELECT project_id FROM user_project_accesses WHERE user_id = @UserId;";
		await using NpgsqlConnection connection = dataSource.CreateConnection();
		IEnumerable<long> ids = await connection.QueryAsync<long>(new CommandDefinition(sql, new { UserId = userId.Value }, cancellationToken: cancellationToken));
		return [.. ids.Select(static id => new ProjectId(id))];
	}

	private async Task ExecuteAsync(string sql, object parameters, CancellationToken cancellationToken)
	{
		if (transaction.Connection is { } connection)
		{
			_ = await connection.ExecuteAsync(new CommandDefinition(sql, parameters, transaction.Transaction, cancellationToken: cancellationToken));
			return;
		}

		await using NpgsqlConnection dataSourceConnection = dataSource.CreateConnection();
		_ = await dataSourceConnection.ExecuteAsync(new CommandDefinition(sql, parameters, cancellationToken: cancellationToken));
	}
}
