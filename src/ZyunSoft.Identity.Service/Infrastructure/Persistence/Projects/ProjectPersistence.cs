using Dapper;

using Npgsql;

using ZyunSoft.Identity.Service.Domain.Project;
using ZyunSoft.Identity.Service.Domain.Project.Exceptions;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.ProjectExternalId;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.ProjectId;
using ZyunSoft.Identity.Service.Infrastructure.Persistence.Projects.Mapping;
using ZyunSoft.Identity.Service.Infrastructure.Persistence.Projects.Models;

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

	private const string DeleteMissingTranslationsSql = """
		DELETE FROM project_translations
		WHERE project_id = @ProjectId
			AND NOT (language = ANY(@Languages));
		""";

	private const string UpsertTranslationsSql = """
		INSERT INTO project_translations (
			project_id,
			language,
			name,
			description
		)
		SELECT
			@ProjectId,
			translation.language,
			translation.name,
			translation.description
		FROM UNNEST(@Languages, @Names, @Descriptions) AS translation(language, name, description)
		ON CONFLICT (project_id, language) DO UPDATE SET
			name = EXCLUDED.name,
			description = EXCLUDED.description;
		""";

	/// <inheritdoc />
	public override async Task<ProjectAggregate> GetByIdAsync(ProjectIdVO id, CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(id);

		return await GetByCachedOrSqlAsync(
			await projectCache.FindByIdAsync(id.Value, cancellationToken),
			SelectByIdSql,
			new { Id = id.Value },
			cancellationToken);
	}

	/// <inheritdoc />
	public override async Task<ProjectAggregate> GetByExternalIdAsync(
		ProjectExternalIdVO externalId,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(externalId);

		return await GetByCachedOrSqlAsync(
			await projectCache.FindByExternalIdAsync(externalId.Value, cancellationToken),
			SelectByExternalIdSql,
			new { ExternalId = externalId.Value },
			cancellationToken);
	}

	/// <inheritdoc />
	public override async Task SaveAsync(ProjectAggregate project, CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(project);

		ProjectModel model = ProjectMapper.ToModel(project);
		ProjectModel? storedModel = model.Id == 0 ? null : await projectCache.FindByIdAsync(model.Id, cancellationToken);
		if (storedModel is null && model.Id != 0)
		{
			storedModel = await LoadProjectModelAsync(
				SelectByIdSql,
				new { model.Id },
				throwIfNotFound: false,
				cancellationToken: cancellationToken);
		}

		var fieldsEqual = storedModel is not null && AreProjectFieldsEqual(storedModel, model);
		var translationsEqual = storedModel is not null && AreTranslationsEqual(storedModel.Translations, model.Translations);

		if (storedModel is not null && fieldsEqual && translationsEqual)
		{
			return;
		}

		await using NpgsqlConnection connection = dataSource.CreateConnection();
		await using NpgsqlTransaction transaction = await connection.BeginTransactionAsync(cancellationToken);

		if (model.Id == 0 || storedModel is null || !fieldsEqual)
		{
			if (model.Id == 0)
			{
				var generatedId = await connection.QuerySingleAsync<long>(
					new CommandDefinition(
						InsertSql,
						model,
						transaction,
						cancellationToken: cancellationToken));

				model = model with { Id = generatedId };
			}
			else
			{
				_ = await connection.ExecuteAsync(
					new CommandDefinition(
						InsertWithIdSql,
						model,
						transaction,
						cancellationToken: cancellationToken));
			}
		}

		if (storedModel is null || !translationsEqual)
		{
			await SyncTranslationsAsync(connection, transaction, model, cancellationToken);
		}

		await transaction.CommitAsync(cancellationToken);
		await projectCache.StoreAsync(model, cancellationToken);
	}

	private async Task<ProjectAggregate> GetBySqlAsync(
		string sql,
		object parameters,
		CancellationToken cancellationToken)
	{
		await using NpgsqlConnection connection = dataSource.CreateConnection();
		using SqlMapper.GridReader reader = await connection.QueryMultipleAsync(
			new CommandDefinition(sql, parameters, cancellationToken: cancellationToken));
		IEnumerable<ProjectModel> projectModels = await reader.ReadAsync<ProjectModel>();
		ProjectModel? model = projectModels.SingleOrDefault() ?? throw new ProjectNotFoundException();
		IReadOnlyCollection<ProjectTranslationModel> translations = [.. await reader.ReadAsync<ProjectTranslationModel>()];
		model = model with { Translations = translations };
		await projectCache.StoreAsync(model, cancellationToken);

		return ProjectMapper.ToDomain(model);
	}

	private async Task<ProjectAggregate> GetByCachedOrSqlAsync(
		ProjectModel? cachedModel,
		string sql,
		object parameters,
		CancellationToken cancellationToken)
	{
		if (cachedModel is not null)
		{
			return ProjectMapper.ToDomain(cachedModel);
		}

		return await GetBySqlAsync(sql, parameters, cancellationToken);
	}

	private async Task<ProjectModel?> LoadProjectModelAsync(
		string sql,
		object parameters,
		bool throwIfNotFound,
		CancellationToken cancellationToken)
	{
		await using NpgsqlConnection connection = dataSource.CreateConnection();
		using SqlMapper.GridReader reader = await connection.QueryMultipleAsync(
			new CommandDefinition(sql, parameters, cancellationToken: cancellationToken));
		IEnumerable<ProjectModel> projectModels = await reader.ReadAsync<ProjectModel>();
		ProjectModel? model = projectModels.SingleOrDefault();
		if (model is null)
		{
			if (throwIfNotFound)
			{
				throw new ProjectNotFoundException();
			}

			return null;
		}

		IReadOnlyCollection<ProjectTranslationModel> translations = [.. await reader.ReadAsync<ProjectTranslationModel>()];
		return model with { Translations = translations };
	}

	private static async Task SyncTranslationsAsync(
		NpgsqlConnection connection,
		NpgsqlTransaction transaction,
		ProjectModel model,
		CancellationToken cancellationToken)
	{
		ProjectTranslationModel[] translations = [.. model.Translations];
		short[] languages = [.. translations.Select(translation => (short)translation.Language)];
		string[] names = [.. translations.Select(translation => translation.Name)];
		string[] descriptions = [.. translations.Select(translation => translation.Description)];

		_ = await connection.ExecuteAsync(
			new CommandDefinition(
				DeleteMissingTranslationsSql,
				new { ProjectId = model.Id, Languages = languages },
				transaction,
				cancellationToken: cancellationToken));

		if (translations.Length == 0)
		{
			return;
		}

		_ = await connection.ExecuteAsync(
			new CommandDefinition(
				UpsertTranslationsSql,
				new
				{
					ProjectId = model.Id,
					Languages = languages,
					Names = names,
					Descriptions = descriptions
				},
				transaction,
				cancellationToken: cancellationToken));
	}

	private static bool AreProjectFieldsEqual(ProjectModel left, ProjectModel right)
	{
		return left.Id == right.Id
			&& left.ExternalId == right.ExternalId
			&& left.OwnerId == right.OwnerId
			&& left.Fingerprint == right.Fingerprint
			&& left.RequiredProviders == right.RequiredProviders
			&& left.AuthDeliveryType == right.AuthDeliveryType
			&& left.AuthDeliveryWebhookUrl == right.AuthDeliveryWebhookUrl
			&& left.AuthDeliveryBrokerExchangeName == right.AuthDeliveryBrokerExchangeName
			&& left.AuthDeliveryBrokerRoutingKey == right.AuthDeliveryBrokerRoutingKey;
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
