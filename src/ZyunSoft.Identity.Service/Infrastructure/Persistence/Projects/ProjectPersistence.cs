using Dapper;

using Npgsql;

using ZyunSoft.Identity.Service.Domain.Project;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.ProjectExternalId;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.ProjectId;
using ZyunSoft.Identity.Service.Infrastructure.Persistence.Projects.Models;
using ZyunSoft.Identity.Service.Infrastructure.Persistence.Projects.Stores.Translation;

namespace ZyunSoft.Identity.Service.Infrastructure.Persistence.Projects;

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
			auth_delivery_broker_exchange_name AS AuthDeliveryBrokerExchangeName,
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
			auth_delivery_broker_exchange_name AS AuthDeliveryBrokerExchangeName,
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
			auth_delivery_broker_exchange_name,
			auth_delivery_broker_routing_key
		)
		VALUES (
			@ExternalId,
			@OwnerId,
			@Fingerprint,
			@RequiredProviders,
			@AuthDeliveryType,
			@AuthDeliveryWebhookUrl,
			@AuthDeliveryBrokerExchangeName,
			@AuthDeliveryBrokerRoutingKey
		)
		ON CONFLICT (external_id) DO UPDATE SET
			owner_id = EXCLUDED.owner_id,
			fingerprint = EXCLUDED.fingerprint,
			required_providers = EXCLUDED.required_providers,
			auth_delivery_type = EXCLUDED.auth_delivery_type,
			auth_delivery_webhook_url = EXCLUDED.auth_delivery_webhook_url,
			auth_delivery_broker_exchange_name = EXCLUDED.auth_delivery_broker_exchange_name,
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
			auth_delivery_broker_exchange_name,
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
			@AuthDeliveryBrokerExchangeName,
			@AuthDeliveryBrokerRoutingKey
		)
		ON CONFLICT (id) DO UPDATE SET
			external_id = EXCLUDED.external_id,
			owner_id = EXCLUDED.owner_id,
			fingerprint = EXCLUDED.fingerprint,
			required_providers = EXCLUDED.required_providers,
			auth_delivery_type = EXCLUDED.auth_delivery_type,
			auth_delivery_webhook_url = EXCLUDED.auth_delivery_webhook_url,
			auth_delivery_broker_exchange_name = EXCLUDED.auth_delivery_broker_exchange_name,
			auth_delivery_broker_routing_key = EXCLUDED.auth_delivery_broker_routing_key;
		""";

	/// <inheritdoc />
	public override async Task<Project?> FindByIdAsync(ProjectId id, CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(id);

		return await FindByCachedOrSqlAsync(
			await projectCache.FindByIdAsync(id.Value, cancellationToken),
			SelectByIdSql,
			new { Id = id.Value },
			cancellationToken);
	}

	/// <inheritdoc />
	public override async Task<Project?> FindByExternalIdAsync(
		ProjectExternalId externalId,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(externalId);

		return await FindByCachedOrSqlAsync(
			await projectCache.FindByExternalIdAsync(externalId.Value, cancellationToken),
			SelectByExternalIdSql,
			new { ExternalId = externalId.Value },
			cancellationToken);
	}

	/// <inheritdoc />
	public override async Task<ProjectId> SaveAsync(
		ProjectData data,
		ProjectId? id = null,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(data);

		ProjectDataModel model = ProjectMapper.ToDataModel(data);
		ProjectModel? storedModel = await LoadExistingModelAsync(model, id, cancellationToken);

		var fieldsEqual = storedModel is not null && ProjectCache.AreProjectFieldsEqual(storedModel, model);
		var translationsEqual = storedModel is not null && ProjectCache.AreTranslationsEqual(storedModel.Translations, model.Translations);

		if (storedModel is not null && fieldsEqual && translationsEqual)
		{
			return new ProjectId(storedModel.Id);
		}

		await using NpgsqlConnection connection = dataSource.CreateConnection();
		await connection.OpenAsync(cancellationToken);
		await using NpgsqlTransaction transaction = await connection.BeginTransactionAsync(cancellationToken);

		ProjectModel savedModel = await UpsertProjectAsync(model, id, connection, transaction, cancellationToken);

		if (storedModel is null || !translationsEqual)
		{
			await ProjectTranslationStore.SyncAsync(
				savedModel.Id,
				savedModel.Translations,
				connection,
				transaction,
				cancellationToken);
		}

		await transaction.CommitAsync(cancellationToken);

		await projectCache.StoreAsync(savedModel, cancellationToken);
		return new ProjectId(savedModel.Id);
	}

	private async Task<ProjectModel?> LoadExistingModelAsync(
		ProjectDataModel model,
		ProjectId? id,
		CancellationToken cancellationToken)
	{
		ProjectModel? cachedModel = id is null
			? await projectCache.FindByExternalIdAsync(model.ExternalId, cancellationToken)
			: await projectCache.FindByIdAsync(id.Value, cancellationToken);

		return cachedModel
			?? (id is null
				? await LoadProjectModelAsync(SelectByExternalIdSql, new { model.ExternalId }, cancellationToken)
				: await LoadProjectModelAsync(SelectByIdSql, new { Id = id.Value }, cancellationToken));
	}

	private static async Task<ProjectModel> UpsertProjectAsync(
		ProjectDataModel model,
		ProjectId? id,
		NpgsqlConnection connection,
		NpgsqlTransaction transaction,
		CancellationToken cancellationToken)
	{
		if (id is null)
		{
			var generatedId = await connection.QuerySingleAsync<long>(
				new CommandDefinition(
					InsertSql,
					model,
					transaction,
					cancellationToken: cancellationToken));

			return ProjectMapper.ToModel(model, generatedId);
		}

		_ = await connection.ExecuteAsync(
			new CommandDefinition(
				InsertWithIdSql,
				model,
				transaction,
				cancellationToken: cancellationToken));

		return ProjectMapper.ToModel(model, id.Value);
	}

	private async Task<Project?> FindBySqlAsync(
		string sql,
		object parameters,
		CancellationToken cancellationToken)
	{
		await using NpgsqlConnection connection = dataSource.CreateConnection();
		using SqlMapper.GridReader reader = await connection.QueryMultipleAsync(
			new CommandDefinition(sql, parameters, cancellationToken: cancellationToken));
		IEnumerable<ProjectModel> projectModels = await reader.ReadAsync<ProjectModel>();
		ProjectModel? model = projectModels.SingleOrDefault();
		if (model is null)
		{
			return null;
		}

		IReadOnlyCollection<ProjectTranslationModel> translations = [.. await reader.ReadAsync<ProjectTranslationModel>()];
		model = model with { Translations = translations };
		await projectCache.StoreAsync(model, cancellationToken);

		return ProjectMapper.ToDomain(model);
	}

	private async Task<Project?> FindByCachedOrSqlAsync(
		ProjectModel? cachedModel,
		string sql,
		object parameters,
		CancellationToken cancellationToken)
	{
		if (cachedModel is not null)
		{
			return ProjectMapper.ToDomain(cachedModel);
		}

		return await FindBySqlAsync(sql, parameters, cancellationToken);
	}

	private async Task<ProjectModel?> LoadProjectModelAsync(
		string sql,
		object parameters,
		CancellationToken cancellationToken)
	{
		await using NpgsqlConnection connection = dataSource.CreateConnection();
		using SqlMapper.GridReader reader = await connection.QueryMultipleAsync(
			new CommandDefinition(sql, parameters, cancellationToken: cancellationToken));
		IEnumerable<ProjectModel> projectModels = await reader.ReadAsync<ProjectModel>();
		ProjectModel? model = projectModels.SingleOrDefault();
		if (model is null)
		{
			return null;
		}

		IReadOnlyCollection<ProjectTranslationModel> translations = [.. await reader.ReadAsync<ProjectTranslationModel>()];
		return model with { Translations = translations };
	}
}
