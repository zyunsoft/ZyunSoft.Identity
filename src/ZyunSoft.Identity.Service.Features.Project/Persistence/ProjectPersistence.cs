using Dapper;

using Npgsql;

using ZyunSoft.Identity.Service.Features.Project.Translation.Persistence;
using ZyunSoft.Identity.Service.Platform.Database.PostgreSql;
using ZyunSoft.Identity.Service.SharedKernel.Pagination;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;

namespace ZyunSoft.Identity.Service.Features.Project.Persistence;

/// <summary>
/// Dapper-репозиторій для проєктів.
/// </summary>
internal sealed class ProjectPersistence(
	NpgsqlDataSource dataSource,
	ProjectCache projectCache,
	PostgreSqlTransaction postgreSqlTransaction) : ProjectRepository
{
	private const string SelectByIdSql = """
		SELECT
			id AS Id,
			external_id AS ExternalId,
			owner_id AS OwnerId,
			secret_hash AS SecretHash,
			required_providers AS RequiredProviders,
			auth_completion_type AS AuthCompletionType,
			auth_completion_redirect_url AS AuthCompletionRedirectUrl,
			auth_completion_event_callback_url AS AuthCompletionEventCallbackUrl,
			auth_completion_broker_exchange_name AS AuthCompletionBrokerExchangeName,
			auth_completion_broker_routing_key AS AuthCompletionBrokerRoutingKey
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
			secret_hash AS SecretHash,
			required_providers AS RequiredProviders,
			auth_completion_type AS AuthCompletionType,
			auth_completion_redirect_url AS AuthCompletionRedirectUrl,
			auth_completion_event_callback_url AS AuthCompletionEventCallbackUrl,
			auth_completion_broker_exchange_name AS AuthCompletionBrokerExchangeName,
			auth_completion_broker_routing_key AS AuthCompletionBrokerRoutingKey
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
			secret_hash,
			required_providers,
			auth_completion_type,
			auth_completion_redirect_url,
			auth_completion_event_callback_url,
			auth_completion_broker_exchange_name,
			auth_completion_broker_routing_key
		)
		VALUES (
			@ExternalId,
			@OwnerId,
			@SecretHash,
			@RequiredProviders,
			@AuthCompletionType,
			@AuthCompletionRedirectUrl,
			@AuthCompletionEventCallbackUrl,
			@AuthCompletionBrokerExchangeName,
			@AuthCompletionBrokerRoutingKey
		)
		ON CONFLICT (external_id) DO UPDATE SET
			owner_id = EXCLUDED.owner_id,
			secret_hash = EXCLUDED.secret_hash,
			required_providers = EXCLUDED.required_providers,
			auth_completion_type = EXCLUDED.auth_completion_type,
			auth_completion_redirect_url = EXCLUDED.auth_completion_redirect_url,
			auth_completion_event_callback_url = EXCLUDED.auth_completion_event_callback_url,
			auth_completion_broker_exchange_name = EXCLUDED.auth_completion_broker_exchange_name,
			auth_completion_broker_routing_key = EXCLUDED.auth_completion_broker_routing_key
		RETURNING id;
		""";

	private const string UpdateSql = """
		UPDATE projects
		SET
			external_id = @ExternalId,
			owner_id = @OwnerId,
			secret_hash = @SecretHash,
			required_providers = @RequiredProviders,
			auth_completion_type = @AuthCompletionType,
			auth_completion_redirect_url = @AuthCompletionRedirectUrl,
			auth_completion_event_callback_url = @AuthCompletionEventCallbackUrl,
			auth_completion_broker_exchange_name = @AuthCompletionBrokerExchangeName,
			auth_completion_broker_routing_key = @AuthCompletionBrokerRoutingKey
		WHERE id = @Id;
		""";

	private const string SelectByOwnerIdSql = """
		SELECT
			id AS Id,
			external_id AS ExternalId,
			owner_id AS OwnerId,
			secret_hash AS SecretHash,
			required_providers AS RequiredProviders,
			auth_completion_type AS AuthCompletionType,
			auth_completion_redirect_url AS AuthCompletionRedirectUrl,
			auth_completion_event_callback_url AS AuthCompletionEventCallbackUrl,
			auth_completion_broker_exchange_name AS AuthCompletionBrokerExchangeName,
			auth_completion_broker_routing_key AS AuthCompletionBrokerRoutingKey
		FROM projects
		WHERE owner_id = @OwnerId
		ORDER BY id;

		SELECT
			project_id AS ProjectId,
			language AS Language,
			name AS Name,
			description AS Description
		FROM project_translations
		WHERE project_id IN (
			SELECT id
			FROM projects
			WHERE owner_id = @OwnerId
		)
		ORDER BY project_id, language;
		""";

	private const string SelectPageByOwnerIdForwardSql = """
		SELECT
			id AS Id,
			external_id AS ExternalId,
			owner_id AS OwnerId,
			secret_hash AS SecretHash,
			required_providers AS RequiredProviders,
			auth_completion_type AS AuthCompletionType,
			auth_completion_redirect_url AS AuthCompletionRedirectUrl,
			auth_completion_event_callback_url AS AuthCompletionEventCallbackUrl,
			auth_completion_broker_exchange_name AS AuthCompletionBrokerExchangeName,
			auth_completion_broker_routing_key AS AuthCompletionBrokerRoutingKey
		FROM projects
		WHERE owner_id = @OwnerId
			AND (@Cursor IS NULL OR id > @Cursor)
		ORDER BY id
		LIMIT @Limit;
		""";

	private const string SelectPageByOwnerIdBackwardSql = """
		SELECT
			id AS Id,
			external_id AS ExternalId,
			owner_id AS OwnerId,
			secret_hash AS SecretHash,
			required_providers AS RequiredProviders,
			auth_completion_type AS AuthCompletionType,
			auth_completion_redirect_url AS AuthCompletionRedirectUrl,
			auth_completion_event_callback_url AS AuthCompletionEventCallbackUrl,
			auth_completion_broker_exchange_name AS AuthCompletionBrokerExchangeName,
			auth_completion_broker_routing_key AS AuthCompletionBrokerRoutingKey
		FROM projects
		WHERE owner_id = @OwnerId
			AND id < @Cursor
		ORDER BY id DESC
		LIMIT @Limit;
		""";

	private const string SelectTranslationsByProjectIdsSql = """
		SELECT
			project_id AS ProjectId,
			language AS Language,
			name AS Name,
			description AS Description
		FROM project_translations
		WHERE project_id = ANY(@ProjectIds)
		ORDER BY project_id, language;
		""";

	private const string DeleteByIdSql = """
		DELETE FROM projects
		WHERE id = @Id;
		""";

	private const string HasAnyByOwnerIdSql = """
		SELECT EXISTS (
			SELECT 1
			FROM projects
			WHERE owner_id = @OwnerId
		);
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
	public override async Task<IReadOnlyCollection<Project>> FindByOwnerIdAsync(
		UserId ownerId,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(ownerId);

		await using NpgsqlConnection connection = dataSource.CreateConnection();
		using SqlMapper.GridReader reader = await connection.QueryMultipleAsync(
			new CommandDefinition(
				SelectByOwnerIdSql,
				new { OwnerId = ownerId.Value },
				cancellationToken: cancellationToken));
		IReadOnlyCollection<ProjectModel> models = [.. await reader.ReadAsync<ProjectModel>()];
		IReadOnlyCollection<ProjectTranslationModel> translations = [.. await reader.ReadAsync<ProjectTranslationModel>()];

		Dictionary<long, IReadOnlyCollection<ProjectTranslationModel>> translationsByProjectId = translations
			.GroupBy(translation => translation.ProjectId)
			.ToDictionary(group => group.Key, group => (IReadOnlyCollection<ProjectTranslationModel>)[.. group]);

		ProjectModel[] modelsWithTranslations = [.. models.Select(model => model with
		{
			Translations = translationsByProjectId.GetValueOrDefault(model.Id, [])
		})];

		await Task.WhenAll(modelsWithTranslations.Select(model => projectCache.StoreAsync(model, cancellationToken)));
		return [.. modelsWithTranslations.Select(ProjectMapper.ToDomain)];
	}

	/// <inheritdoc />
	public override async Task<CursorPage<Project>> FindPageByOwnerIdAsync(
		UserId ownerId,
		long? cursor,
		bool previous,
		int pageSize,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(ownerId);
		ArgumentOutOfRangeException.ThrowIfLessThan(pageSize, 1);
		if (previous && cursor is null)
		{
			throw new ArgumentNullException(nameof(cursor));
		}

		await using NpgsqlConnection connection = dataSource.CreateConnection();
		ProjectModel[] loadedModels = [.. await connection.QueryAsync<ProjectModel>(new CommandDefinition(
			previous ? SelectPageByOwnerIdBackwardSql : SelectPageByOwnerIdForwardSql,
			new { OwnerId = ownerId.Value, Cursor = cursor, Limit = pageSize + 1 },
			cancellationToken: cancellationToken))];
		var hasAdjacentPage = loadedModels.Length > pageSize;
		ProjectModel[] pageModels = [.. loadedModels.Take(pageSize)];
		if (previous)
		{
			Array.Reverse(pageModels);
		}

		if (pageModels.Length == 0)
		{
			return new CursorPage<Project>([], null, null);
		}

		long[] projectIds = [.. pageModels.Select(static model => model.Id)];
		IReadOnlyCollection<ProjectTranslationModel> translations = [.. await connection.QueryAsync<ProjectTranslationModel>(
			new CommandDefinition(SelectTranslationsByProjectIdsSql, new { ProjectIds = projectIds }, cancellationToken: cancellationToken))];
		Dictionary<long, IReadOnlyCollection<ProjectTranslationModel>> translationsByProjectId = translations
			.GroupBy(static translation => translation.ProjectId)
			.ToDictionary(group => group.Key, group => (IReadOnlyCollection<ProjectTranslationModel>)[.. group]);
		ProjectModel[] modelsWithTranslations = [.. pageModels.Select(model => model with
		{
			Translations = translationsByProjectId.GetValueOrDefault(model.Id, [])
		})];
		await Task.WhenAll(modelsWithTranslations.Select(model => projectCache.StoreAsync(model, cancellationToken)));

		long? nextCursor = previous || hasAdjacentPage ? modelsWithTranslations[^1].Id : null;
		long? previousCursor = previous ? (hasAdjacentPage ? modelsWithTranslations[0].Id : null) : cursor is null ? null : modelsWithTranslations[0].Id;
		return new CursorPage<Project>(
			[.. modelsWithTranslations.Select(ProjectMapper.ToDomain)],
			nextCursor,
			previousCursor);
	}

	/// <inheritdoc />
	public override async Task<bool> HasAnyByOwnerIdAsync(
		UserId ownerId,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(ownerId);

		if (postgreSqlTransaction.Connection is { } transactionConnection)
		{
			return await transactionConnection.QuerySingleAsync<bool>(
				new CommandDefinition(
					HasAnyByOwnerIdSql,
					new { OwnerId = ownerId.Value },
					postgreSqlTransaction.Transaction,
					cancellationToken: cancellationToken));
		}

		await using NpgsqlConnection connection = dataSource.CreateConnection();
		return await connection.QuerySingleAsync<bool>(
			new CommandDefinition(
				HasAnyByOwnerIdSql,
				new { OwnerId = ownerId.Value },
				cancellationToken: cancellationToken));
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

	/// <inheritdoc />
	public override async Task DeleteAsync(ProjectId id, CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(id);

		await using NpgsqlConnection connection = dataSource.CreateConnection();
		_ = await connection.ExecuteAsync(
			new CommandDefinition(
				DeleteByIdSql,
				new { Id = id.Value },
				cancellationToken: cancellationToken));

		await projectCache.RemoveByIdAsync(id.Value, cancellationToken);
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

		ProjectModel modelWithId = ProjectMapper.ToModel(model, id.Value);
		_ = await connection.ExecuteAsync(
			new CommandDefinition(
				UpdateSql,
				modelWithId,
				transaction,
				cancellationToken: cancellationToken));

		return modelWithId;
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
