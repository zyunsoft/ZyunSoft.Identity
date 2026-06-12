using Dapper;

using Npgsql;

using ZyunSoft.Identity.Service.Domain.Project;
using ZyunSoft.Identity.Service.Domain.Project.Exceptions;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.ProjectExternalId;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.ProjectId;
using ZyunSoft.Identity.Service.Infrastructure.Persistence.Tables.Projects.Models;
using ZyunSoft.Identity.Service.Infrastructure.Persistence.Tables.Projects.Mapping;

namespace ZyunSoft.Identity.Service.Infrastructure.Persistence.Tables.Projects;

/// <summary>
/// Dapper-репозиторій для проєктів.
/// </summary>
internal sealed class ProjectPersistence(
	NpgsqlDataSource dataSource,
	ProjectCache projectCache) : ProjectRepository
{
	private const string SelectByIdSql = """
		SELECT
			id AS Id,
			external_id AS ExternalId,
			owner_id AS OwnerId,
			fingerprint AS Fingerprint,
			required_providers AS RequiredProviders,
			auth_delivery_type AS AuthDeliveryType,
			auth_delivery_webhook_url AS AuthDeliveryWebhookUrl,
			auth_delivery_broker_target AS AuthDeliveryBrokerTarget,
			auth_delivery_broker_routing_key AS AuthDeliveryBrokerRoutingKey
		FROM projects
		WHERE id = @Id;

		SELECT
			language AS Language,
			name AS Name,
			description AS Description
		FROM project_translations
		WHERE project_id = @Id
		ORDER BY language;
		""";

	private const string SelectByExternalIdSql = """
		SELECT
			id AS Id,
			external_id AS ExternalId,
			owner_id AS OwnerId,
			fingerprint AS Fingerprint,
			required_providers AS RequiredProviders,
			auth_delivery_type AS AuthDeliveryType,
			auth_delivery_webhook_url AS AuthDeliveryWebhookUrl,
			auth_delivery_broker_target AS AuthDeliveryBrokerTarget,
			auth_delivery_broker_routing_key AS AuthDeliveryBrokerRoutingKey
		FROM projects
		WHERE external_id = @ExternalId;

		SELECT
			language AS Language,
			name AS Name,
			description AS Description
		FROM project_translations
		WHERE project_id = (
			SELECT id
			FROM projects
			WHERE external_id = @ExternalId
		)
		ORDER BY language;
		""";

	private const string InsertSql = """
		INSERT INTO projects (
			external_id,
			owner_id,
			fingerprint,
			required_providers,
			auth_delivery_type,
			auth_delivery_webhook_url,
			auth_delivery_broker_target,
			auth_delivery_broker_routing_key
		)
		VALUES (
			@ExternalId,
			@OwnerId,
			@Fingerprint,
			@RequiredProviders,
			@AuthDeliveryType,
			@AuthDeliveryWebhookUrl,
			@AuthDeliveryBrokerTarget,
			@AuthDeliveryBrokerRoutingKey
		)
		ON CONFLICT (external_id) DO UPDATE SET
			owner_id = EXCLUDED.owner_id,
			fingerprint = EXCLUDED.fingerprint,
			required_providers = EXCLUDED.required_providers,
			auth_delivery_type = EXCLUDED.auth_delivery_type,
			auth_delivery_webhook_url = EXCLUDED.auth_delivery_webhook_url,
			auth_delivery_broker_target = EXCLUDED.auth_delivery_broker_target,
			auth_delivery_broker_routing_key = EXCLUDED.auth_delivery_broker_routing_key
		RETURNING id;
		""";

	private const string InsertWithIdSql = """
		INSERT INTO projects (
			id,
			external_id,
			owner_id,
			fingerprint,
			required_providers,
			auth_delivery_type,
			auth_delivery_webhook_url,
			auth_delivery_broker_target,
			auth_delivery_broker_routing_key
		)
		VALUES (
			@Id,
			@ExternalId,
			@OwnerId,
			@Fingerprint,
			@RequiredProviders,
			@AuthDeliveryType,
			@AuthDeliveryWebhookUrl,
			@AuthDeliveryBrokerTarget,
			@AuthDeliveryBrokerRoutingKey
		)
		ON CONFLICT (id) DO UPDATE SET
			external_id = EXCLUDED.external_id,
			owner_id = EXCLUDED.owner_id,
			fingerprint = EXCLUDED.fingerprint,
			required_providers = EXCLUDED.required_providers,
			auth_delivery_type = EXCLUDED.auth_delivery_type,
			auth_delivery_webhook_url = EXCLUDED.auth_delivery_webhook_url,
			auth_delivery_broker_target = EXCLUDED.auth_delivery_broker_target,
			auth_delivery_broker_routing_key = EXCLUDED.auth_delivery_broker_routing_key;
		""";

	private const string DeleteTranslationsSql = """
		DELETE FROM project_translations
		WHERE project_id = @ProjectId;
		""";

	private const string InsertTranslationSql = """
		INSERT INTO project_translations (
			project_id,
			language,
			name,
			description
		)
		VALUES (
			@ProjectId,
			@Language,
			@Name,
			@Description
		)
		ON CONFLICT (project_id, language) DO UPDATE SET
			name = EXCLUDED.name,
			description = EXCLUDED.description;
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

		await using NpgsqlConnection connection = dataSource.CreateConnection();
		await using NpgsqlTransaction transaction = await connection.BeginTransactionAsync();

		if (model.Id == 0)
		{
			var generatedId = await connection.QuerySingleAsync<long>(
				InsertSql,
				model,
				transaction);

			ProjectModel persistedModel = model with { Id = generatedId };
			await SyncTranslationsAsync(connection, transaction, persistedModel);
			await transaction.CommitAsync();
			await projectCache.StoreAsync(persistedModel);
			return;
		}

		_ = await connection.ExecuteAsync(
			InsertWithIdSql,
			model,
			transaction);

		await SyncTranslationsAsync(connection, transaction, model);
		await transaction.CommitAsync();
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
		return cachedModel is null || !AreEqual(cachedModel, model);
	}

	private async Task<ProjectAggregate> GetBySqlAsync(string sql, object parameters)
	{
		await using NpgsqlConnection connection = dataSource.CreateConnection();
		using SqlMapper.GridReader reader = await connection.QueryMultipleAsync(sql, parameters);
		IEnumerable<ProjectModel> projectModels = await reader.ReadAsync<ProjectModel>();
		ProjectModel? model = projectModels.SingleOrDefault() ?? throw new ProjectNotFoundException();
		IReadOnlyCollection<ProjectTranslationModel> translations = [.. await reader.ReadAsync<ProjectTranslationModel>()];
		model = model with { Translations = translations };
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

	private async Task SyncTranslationsAsync(
		NpgsqlConnection connection,
		NpgsqlTransaction transaction,
		ProjectModel model)
	{
		_ = await connection.ExecuteAsync(
			DeleteTranslationsSql,
			new { ProjectId = model.Id },
			transaction);

		foreach (ProjectTranslationModel translation in model.Translations)
		{
			_ = await connection.ExecuteAsync(
				InsertTranslationSql,
				new
				{
					ProjectId = model.Id,
					Language = (short)translation.Language,
					translation.Name,
					translation.Description
				},
				transaction);
		}
	}

	private static bool AreEqual(ProjectModel left, ProjectModel right)
	{
		return left.Id == right.Id
			&& left.ExternalId == right.ExternalId
			&& left.OwnerId == right.OwnerId
			&& left.Fingerprint == right.Fingerprint
			&& left.RequiredProviders == right.RequiredProviders
			&& left.AuthDeliveryType == right.AuthDeliveryType
			&& left.AuthDeliveryWebhookUrl == right.AuthDeliveryWebhookUrl
			&& left.AuthDeliveryBrokerTarget == right.AuthDeliveryBrokerTarget
			&& left.AuthDeliveryBrokerRoutingKey == right.AuthDeliveryBrokerRoutingKey
			&& AreTranslationsEqual(left.Translations, right.Translations);
	}

	private static bool AreTranslationsEqual(
		IReadOnlyCollection<ProjectTranslationModel> left,
		IReadOnlyCollection<ProjectTranslationModel> right)
	{
		ProjectTranslationModel[] leftOrdered = [.. left.OrderBy(translation => translation.Language)];
		ProjectTranslationModel[] rightOrdered = [.. right.OrderBy(translation => translation.Language)];

		return leftOrdered.Length == rightOrdered.Length
			&& leftOrdered.Zip(rightOrdered).All(pair =>
				pair.First.Language == pair.Second.Language
				&& pair.First.Name == pair.Second.Name
				&& pair.First.Description == pair.Second.Description);
	}
}
