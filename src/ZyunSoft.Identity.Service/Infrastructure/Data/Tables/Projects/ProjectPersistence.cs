using Dapper;

using Npgsql;

using ZyunSoft.Identity.Service.Domain.Project;
using ZyunSoft.Identity.Service.Domain.Project.Exceptions;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.ProjectExternalId;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.ProjectId;
using ZyunSoft.Identity.Service.Infrastructure.Data.Shared;

namespace ZyunSoft.Identity.Service.Infrastructure.Data.Tables.Projects;

/// <summary>
/// Dapper-репозиторій для проєктів.
/// </summary>
internal sealed class ProjectPersistence(
	DatabaseConnectionFactory connectionFactory,
	ProjectCache projectCache) : ProjectRepository
{
	private const string SelectByIdSql = """
		SELECT
			id AS Id,
			external_id AS ExternalId,
			owner_id AS OwnerId,
			name AS Name,
			description AS Description,
			fingerprint AS Fingerprint,
			required_providers AS RequiredProviders
		FROM projects
		WHERE id = @Id;
		""";

	private const string SelectByExternalIdSql = """
		SELECT
			id AS Id,
			external_id AS ExternalId,
			owner_id AS OwnerId,
			name AS Name,
			description AS Description,
			fingerprint AS Fingerprint,
			required_providers AS RequiredProviders
		FROM projects
		WHERE external_id = @ExternalId;
		""";

	private const string InsertSql = """
		INSERT INTO projects (
			external_id,
			name,
			description,
			owner_id,
			fingerprint,
			required_providers
		)
		VALUES (
			@ExternalId,
			@Name,
			@Description,
			@OwnerId,
			@Fingerprint,
			@RequiredProviders
		)
		ON CONFLICT (external_id) DO UPDATE SET
			name = EXCLUDED.name,
			description = EXCLUDED.description,
			owner_id = EXCLUDED.owner_id,
			fingerprint = EXCLUDED.fingerprint,
			required_providers = EXCLUDED.required_providers
		RETURNING id;
		""";

	private const string InsertWithIdSql = """
		INSERT INTO projects (
			id,
			external_id,
			name,
			description,
			owner_id,
			fingerprint,
			required_providers
		)
		VALUES (
			@Id,
			@ExternalId,
			@Name,
			@Description,
			@OwnerId,
			@Fingerprint,
			@RequiredProviders
		)
		ON CONFLICT (id) DO UPDATE SET
			external_id = EXCLUDED.external_id,
			name = EXCLUDED.name,
			description = EXCLUDED.description,
			owner_id = EXCLUDED.owner_id,
			fingerprint = EXCLUDED.fingerprint,
			required_providers = EXCLUDED.required_providers;
		""";

	/// <inheritdoc />
	public override async Task<ProjectAggregate> GetByIdAsync(ProjectIdVO id)
	{
		ArgumentNullException.ThrowIfNull(id);

		return await GetByCachedOrSqlAsync(
			await projectCache.FindByIdAsync(id.Value),
			SelectByIdSql,
			new { Id = id.Value });
	}

	/// <inheritdoc />
	public override async Task<ProjectAggregate> GetByExternalIdAsync(ProjectExternalIdVO externalId)
	{
		ArgumentNullException.ThrowIfNull(externalId);

		return await GetByCachedOrSqlAsync(
			await projectCache.FindByExternalIdAsync(externalId.Value),
			SelectByExternalIdSql,
			new { ExternalId = externalId.Value });
	}

	/// <inheritdoc />
	public override async Task SaveAsync(ProjectAggregate project)
	{
		ArgumentNullException.ThrowIfNull(project);

		ProjectModel model = ProjectMapper.ToModel(project);
		if (!await ShouldSaveAsync(model))
		{
			return;
		}

		await using NpgsqlConnection connection = connectionFactory.CreateConnection();

		if (model.Id == 0)
		{
			var generatedId = await connection.QuerySingleAsync<long>(
				InsertSql,
				model);

			ProjectModel persistedModel = model with { Id = generatedId };
			await projectCache.StoreAsync(persistedModel);
			return;
		}

		_ = await connection.ExecuteAsync(
			InsertWithIdSql,
			model);

		await projectCache.StoreAsync(model);
	}

	private async Task<bool> ShouldSaveAsync(ProjectModel model)
	{
		ArgumentNullException.ThrowIfNull(model);

		if (model.Id == 0)
		{
			return true;
		}

		ProjectModel? cachedModel = await projectCache.FindByIdAsync(model.Id);
		return cachedModel is null || cachedModel != model;
	}

	private async Task<ProjectAggregate> GetBySqlAsync(string sql, object parameters)
	{
		await using NpgsqlConnection connection = connectionFactory.CreateConnection();
		ProjectModel? model = await connection.QuerySingleOrDefaultAsync<ProjectModel>(sql, parameters) ?? throw new ProjectNotFoundException();
		await projectCache.StoreAsync(model);

		return ProjectMapper.ToDomain(model);
	}

	private async Task<ProjectAggregate> GetByCachedOrSqlAsync(ProjectModel? cachedModel, string sql, object parameters)
	{
		if (cachedModel is not null)
		{
			return ProjectMapper.ToDomain(cachedModel);
		}

		return await GetBySqlAsync(sql, parameters);
	}
}
