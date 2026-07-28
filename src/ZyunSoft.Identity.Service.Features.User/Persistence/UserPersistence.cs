using Dapper;

using Npgsql;

using ZyunSoft.Identity.Service.Features.User.ExternalAccount.Persistence;
using ZyunSoft.Identity.Service.Platform.Database.PostgreSql;
using ZyunSoft.Identity.Service.SharedKernel.Enums;
using ZyunSoft.Identity.Service.SharedKernel.Pagination;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.Nickname;

namespace ZyunSoft.Identity.Service.Features.User.Persistence;

/// <summary>
/// Persistence-реалізація для користувачів.
/// </summary>
internal sealed class UserPersistence(
	NpgsqlDataSource dataSource,
	UserCache userCache,
	PostgreSqlTransaction postgreSqlTransaction) : UserRepository
{
	private const string ExistsByNicknameSql = """
		SELECT EXISTS (
			SELECT 1
			FROM users
			WHERE nickname = @Nickname
		);
		""";

	private const string SelectByIdSql = """
		SELECT
			id AS Id,
			external_id AS ExternalId,
			nickname AS Nickname,
			permissions AS Permissions,
			totp_secret AS TotpSecret,
			created_at AS CreatedAt,
			updated_at AS UpdatedAt
		FROM users
		WHERE id = @Id;

		SELECT
			user_id AS UserId,
			provider AS Provider,
			provider_id AS ProviderId
		FROM user_external_accounts
		WHERE user_id = @Id
		ORDER BY provider, provider_id;
		""";

	private const string SelectByIdFieldsSql = """
		SELECT
			id AS Id,
			external_id AS ExternalId,
			nickname AS Nickname,
			permissions AS Permissions,
			totp_secret AS TotpSecret,
			created_at AS CreatedAt,
			updated_at AS UpdatedAt
		FROM users
		WHERE id = @Id;
		""";

	private const string SelectByExternalIdFieldsSql = """
		SELECT
			id AS Id,
			external_id AS ExternalId,
			nickname AS Nickname,
			permissions AS Permissions,
			totp_secret AS TotpSecret,
			created_at AS CreatedAt,
			updated_at AS UpdatedAt
		FROM users
		WHERE external_id = @ExternalId;
		""";

	private const string SelectByExternalIdSql = """
		SELECT
			id AS Id,
			external_id AS ExternalId,
			nickname AS Nickname,
			permissions AS Permissions,
			totp_secret AS TotpSecret,
			created_at AS CreatedAt,
			updated_at AS UpdatedAt
		FROM users
		WHERE external_id = @ExternalId;

		SELECT
			user_id AS UserId,
			provider AS Provider,
			provider_id AS ProviderId
		FROM user_external_accounts
		WHERE user_id = (
			SELECT id
			FROM users
			WHERE external_id = @ExternalId
		)
		ORDER BY provider, provider_id;
		""";

	private const string SelectExistingExternalIdsSql = """
		SELECT external_id
		FROM users
		WHERE external_id = ANY(@ExternalIds);
		""";

	private const string SelectByNicknameSql = """
		SELECT
			id AS Id,
			external_id AS ExternalId,
			nickname AS Nickname,
			permissions AS Permissions,
			totp_secret AS TotpSecret,
			created_at AS CreatedAt,
			updated_at AS UpdatedAt
		FROM users
		WHERE nickname = @Nickname;

		SELECT
			user_id AS UserId,
			provider AS Provider,
			provider_id AS ProviderId
		FROM user_external_accounts
		WHERE user_id = (
			SELECT id
			FROM users
			WHERE nickname = @Nickname
		)
		ORDER BY provider, provider_id;
		""";

	private const string SelectByProviderSql = """
		SELECT
			id AS Id,
			external_id AS ExternalId,
			nickname AS Nickname,
			permissions AS Permissions,
			totp_secret AS TotpSecret,
			created_at AS CreatedAt,
			updated_at AS UpdatedAt
		FROM users u
		INNER JOIN user_external_accounts a ON a.user_id = u.id
		WHERE a.provider = @Provider
			AND a.provider_id = @ProviderId;

		SELECT
			user_id AS UserId,
			provider AS Provider,
			provider_id AS ProviderId
		FROM user_external_accounts
		WHERE user_id = (
			SELECT user_id
			FROM user_external_accounts
			WHERE provider = @Provider
				AND provider_id = @ProviderId
		)
		ORDER BY provider, provider_id;
		""";

	private const string SearchIdsSql = """
		SELECT found.id
		FROM
		(
			SELECT DISTINCT u.id, u.nickname
			FROM users u
			LEFT JOIN user_external_accounts account ON account.user_id = u.id
			WHERE u.nickname ILIKE @Pattern
				OR CAST(u.external_id AS TEXT) ILIKE @Pattern
				OR account.provider_id ILIKE @Pattern
		) found
		ORDER BY found.nickname, found.id
		LIMIT @Limit;
		""";

	private const string SearchPageIdsForwardSql = """
		SELECT found.id
		FROM
		(
			SELECT DISTINCT u.id
			FROM users u
			LEFT JOIN user_external_accounts account ON account.user_id = u.id
			WHERE u.nickname ILIKE @Pattern
				OR CAST(u.external_id AS TEXT) ILIKE @Pattern
				OR account.provider_id ILIKE @Pattern
		) found
		WHERE @Cursor IS NULL OR found.id > @Cursor
		ORDER BY found.id
		LIMIT @Limit;
		""";

	private const string SearchPageIdsBackwardSql = """
		SELECT found.id
		FROM
		(
			SELECT DISTINCT u.id
			FROM users u
			LEFT JOIN user_external_accounts account ON account.user_id = u.id
			WHERE u.nickname ILIKE @Pattern
				OR CAST(u.external_id AS TEXT) ILIKE @Pattern
				OR account.provider_id ILIKE @Pattern
		) found
		WHERE found.id < @Cursor
		ORDER BY found.id DESC
		LIMIT @Limit;
		""";

	private const string InsertSql = """
		INSERT INTO users (
			external_id,
			nickname,
			permissions,
			totp_secret,
			created_at,
			updated_at
		)
		VALUES (
			@ExternalId,
			@Nickname,
			@Permissions,
			@TotpSecret,
			@CreatedAt,
			@UpdatedAt
		)
		ON CONFLICT (external_id) DO UPDATE SET
			nickname = EXCLUDED.nickname,
			permissions = EXCLUDED.permissions,
			totp_secret = EXCLUDED.totp_secret,
			updated_at = EXCLUDED.updated_at
		RETURNING id;
		""";

	private const string UpdateSql = """
		UPDATE users
		SET
			external_id = @ExternalId,
			nickname = @Nickname,
			permissions = @Permissions,
			totp_secret = @TotpSecret,
			updated_at = @UpdatedAt
		WHERE id = @Id;
		""";

	private const string DeleteByIdSql = """
		DELETE FROM users
		WHERE id = @Id;
		""";

	/// <inheritdoc />
	public override async Task<User?> FindByIdAsync(UserId id, CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(id);

		return await FindByCachedOrSqlAsync(
			await userCache.FindByIdAsync(id.Value, cancellationToken),
			SelectByIdSql,
			new { Id = id.Value },
			cancellationToken);
	}

	/// <inheritdoc />
	public override async Task<User?> FindByExternalIdAsync(
		UserExternalId externalId,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(externalId);

		return await FindByCachedOrSqlAsync(
			await userCache.FindByExternalIdAsync(externalId.Value, cancellationToken),
			SelectByExternalIdSql,
			new { ExternalId = externalId.Value },
			cancellationToken);
	}

	/// <inheritdoc />
	public override async Task<IReadOnlySet<UserExternalId>> FindExistingExternalIdsAsync(
		IReadOnlyCollection<UserExternalId> externalIds,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(externalIds);
		if (externalIds.Count == 0)
		{
			return new HashSet<UserExternalId>();
		}

		var parameters = new { ExternalIds = externalIds.Select(externalId => externalId.Value).ToArray() };
		IEnumerable<Guid> existingExternalIds;
		if (postgreSqlTransaction.Connection is { } transactionConnection)
		{
			existingExternalIds = await transactionConnection.QueryAsync<Guid>(
				new CommandDefinition(
					SelectExistingExternalIdsSql,
					parameters,
					postgreSqlTransaction.Transaction,
					cancellationToken: cancellationToken));
		}
		else
		{
			await using NpgsqlConnection connection = dataSource.CreateConnection();
			existingExternalIds = await connection.QueryAsync<Guid>(
				new CommandDefinition(SelectExistingExternalIdsSql, parameters, cancellationToken: cancellationToken));
		}

		return existingExternalIds.Select(externalId => new UserExternalId(externalId)).ToHashSet();
	}

	/// <inheritdoc />
	public override async Task<User?> FindByNicknameAsync(
		Nickname nickname,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(nickname);

		return await FindByCachedOrSqlAsync(
			await userCache.FindByNicknameAsync(nickname.Value, cancellationToken),
			SelectByNicknameSql,
			new { Nickname = nickname.Value },
			cancellationToken);
	}

	/// <inheritdoc />
	public override async Task<bool> ExistsByNicknameAsync(
		Nickname nickname,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(nickname);

		UserModel? cachedModel = await userCache.FindByNicknameAsync(nickname.Value, cancellationToken);
		if (cachedModel is not null)
		{
			return true;
		}

		if (postgreSqlTransaction.Connection is { } transactionConnection)
		{
			return await transactionConnection.QuerySingleAsync<bool>(
				new CommandDefinition(
					ExistsByNicknameSql,
					new { Nickname = nickname.Value },
					postgreSqlTransaction.Transaction,
					cancellationToken: cancellationToken));
		}

		await using NpgsqlConnection connection = dataSource.CreateConnection();
		return await connection.QuerySingleAsync<bool>(
			new CommandDefinition(
				ExistsByNicknameSql,
				new { Nickname = nickname.Value },
				cancellationToken: cancellationToken));
	}

	/// <inheritdoc />
	public override async Task<User?> FindByProviderAsync(
		Provider provider,
		string providerId,
		CancellationToken cancellationToken = default)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(providerId);

		return await FindByCachedOrSqlAsync(
			await userCache.FindByProviderAsync(provider, providerId, cancellationToken),
			SelectByProviderSql,
			new
			{
				Provider = (long)provider,
				ProviderId = providerId.Trim()
			},
			cancellationToken);
	}

	/// <inheritdoc />
	public override async Task<IReadOnlyCollection<User>> SearchAsync(
		string query,
		int limit,
		CancellationToken cancellationToken = default)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(query);
		ArgumentOutOfRangeException.ThrowIfLessThan(limit, 1);

		var parameters = new { Pattern = $"%{query.Trim()}%", Limit = limit };
		IEnumerable<long> ids;
		if (postgreSqlTransaction.Connection is { } transactionConnection)
		{
			ids = await transactionConnection.QueryAsync<long>(new CommandDefinition(
				SearchIdsSql,
				parameters,
				postgreSqlTransaction.Transaction,
				cancellationToken: cancellationToken));
		}
		else
		{
			await using NpgsqlConnection connection = dataSource.CreateConnection();
			ids = await connection.QueryAsync<long>(new CommandDefinition(SearchIdsSql, parameters, cancellationToken: cancellationToken));
		}

		Task<User?>[] loadingUsers = [.. ids.Select(id => FindByIdAsync(new UserId(id), cancellationToken))];
		User?[] users = await Task.WhenAll(loadingUsers);
		return [.. users.Where(static user => user is not null).Select(static user => user!)];
	}

	/// <inheritdoc />
	public override async Task<CursorPage<User>> SearchPageAsync(
		string query,
		long? cursor,
		bool previous,
		int pageSize,
		CancellationToken cancellationToken = default)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(query);
		ArgumentOutOfRangeException.ThrowIfLessThan(pageSize, 1);
		if (previous && cursor is null)
		{
			throw new ArgumentNullException(nameof(cursor));
		}

		var parameters = new { Pattern = $"%{query.Trim()}%", Cursor = cursor, Limit = pageSize + 1 };
		IEnumerable<long> ids;
		if (postgreSqlTransaction.Connection is { } transactionConnection)
		{
			ids = await transactionConnection.QueryAsync<long>(new CommandDefinition(
				previous ? SearchPageIdsBackwardSql : SearchPageIdsForwardSql,
				parameters,
				postgreSqlTransaction.Transaction,
				cancellationToken: cancellationToken));
		}
		else
		{
			await using NpgsqlConnection connection = dataSource.CreateConnection();
			ids = await connection.QueryAsync<long>(new CommandDefinition(
				previous ? SearchPageIdsBackwardSql : SearchPageIdsForwardSql,
				parameters,
				cancellationToken: cancellationToken));
		}

		long[] loadedIds = [.. ids];
		var hasAdjacentPage = loadedIds.Length > pageSize;
		long[] pageIds = [.. loadedIds.Take(pageSize)];
		if (previous)
		{
			Array.Reverse(pageIds);
		}

		Task<User?>[] loadingUsers = [.. pageIds.Select(id => FindByIdAsync(new UserId(id), cancellationToken))];
		User[] users = [.. (await Task.WhenAll(loadingUsers)).OfType<User>()];
		if (users.Length == 0)
		{
			return new CursorPage<User>([], null, null);
		}

		long? nextCursor = previous || hasAdjacentPage ? users[^1].Id.Value : null;
		long? previousCursor = previous ? (hasAdjacentPage ? users[0].Id.Value : null) : cursor is null ? null : users[0].Id.Value;
		return new CursorPage<User>(users, nextCursor, previousCursor);
	}

	/// <inheritdoc />
	public override async Task<UserId> SaveAsync(
		UserData data,
		UserId? id = null,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(data);

		return await postgreSqlTransaction.ExecuteAsync(
			transactionCancellationToken => SaveInTransactionAsync(data, id, transactionCancellationToken),
			cancellationToken);
	}

	/// <inheritdoc />
	public override async Task DeleteAsync(UserId id, CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(id);

		_ = await postgreSqlTransaction.ExecuteAsync(async transactionCancellationToken =>
		{
			NpgsqlConnection connection = postgreSqlTransaction.Connection
				?? throw new InvalidOperationException("Видалення користувача має виконуватися в PostgreSQL-транзакції.");
			_ = await connection.ExecuteAsync(
				new CommandDefinition(
					DeleteByIdSql,
					new { Id = id.Value },
					postgreSqlTransaction.Transaction,
					cancellationToken: transactionCancellationToken));
			postgreSqlTransaction.RegisterPostCommit(() => userCache.RemoveByIdAsync(id.Value, CancellationToken.None));
			return true;
		}, cancellationToken);
	}

	private async Task<UserId> SaveInTransactionAsync(
		UserData data,
		UserId? id,
		CancellationToken cancellationToken)
	{
		UserDataModel model = UserMapper.ToDataModel(data);
		UserModel? storedModel = await LoadExistingModelAsync(model, id, cancellationToken);

		var fieldsEqual = storedModel is not null && UserCache.AreUserFieldsEqual(storedModel, model);
		NpgsqlConnection connection = postgreSqlTransaction.Connection
			?? throw new InvalidOperationException("Збереження користувача має виконуватися в PostgreSQL-транзакції.");
		NpgsqlTransaction transaction = postgreSqlTransaction.Transaction
			?? throw new InvalidOperationException("Збереження користувача має виконуватися в PostgreSQL-транзакції.");

		UserModel savedModel = storedModel is not null && fieldsEqual
			? UserMapper.ToModel(model, storedModel.Id)
			: await UpsertUserAsync(model, id, connection, transaction, cancellationToken);

		await UserExternalAccountStore.SyncAsync(
			savedModel.Id,
			savedModel.ExternalAccounts,
			connection,
			transaction,
			cancellationToken);

		postgreSqlTransaction.RegisterPostCommit(() => userCache.StoreAsync(savedModel, CancellationToken.None));
		return new UserId(savedModel.Id);
	}

	private async Task<UserModel?> LoadExistingModelAsync(
		UserDataModel model,
		UserId? id,
		CancellationToken cancellationToken)
	{
		UserModel? cachedModel = id is null
			? await userCache.FindByExternalIdAsync(model.ExternalId, cancellationToken)
			: await userCache.FindByIdAsync(id.Value, cancellationToken);

		return cachedModel
			?? (id is null
				? await LoadUserFieldsModelAsync(SelectByExternalIdFieldsSql, new { model.ExternalId }, cancellationToken)
				: await LoadUserFieldsModelAsync(SelectByIdFieldsSql, new { Id = id.Value }, cancellationToken));
	}

	private static async Task<UserModel> UpsertUserAsync(
		UserDataModel model,
		UserId? id,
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

			return UserMapper.ToModel(model, generatedId);
		}

		_ = await connection.ExecuteAsync(
			new CommandDefinition(
				UpdateSql,
				new
				{
					Id = id.Value,
					model.ExternalId,
					model.Nickname,
					model.Permissions,
					model.TotpSecret,
					model.UpdatedAt
				},
				transaction,
				cancellationToken: cancellationToken));

		return UserMapper.ToModel(model, id.Value);
	}

	private async Task<User?> FindBySqlAsync(
		string sql,
		object parameters,
		CancellationToken cancellationToken)
	{
		UserModel? model = await LoadUserModelAsync(sql, parameters, cancellationToken: cancellationToken);
		if (model is null)
		{
			return null;
		}

		await userCache.StoreAsync(model, cancellationToken);

		return UserMapper.ToDomain(model);
	}

	private async Task<UserModel?> LoadUserModelAsync(
		string sql,
		object parameters,
		CancellationToken cancellationToken)
	{
		if (postgreSqlTransaction.Connection is { } transactionConnection)
		{
			using SqlMapper.GridReader transactionReader = await transactionConnection.QueryMultipleAsync(
				new CommandDefinition(sql, parameters, postgreSqlTransaction.Transaction, cancellationToken: cancellationToken));
			return await ReadUserModelAsync(transactionReader);
		}

		await using NpgsqlConnection connection = dataSource.CreateConnection();
		using SqlMapper.GridReader reader = await connection.QueryMultipleAsync(
			new CommandDefinition(sql, parameters, cancellationToken: cancellationToken));
		return await ReadUserModelAsync(reader);
	}

	private static async Task<UserModel?> ReadUserModelAsync(SqlMapper.GridReader reader)
	{
		IEnumerable<UserModel> userModels = await reader.ReadAsync<UserModel>();
		UserModel? model = userModels.SingleOrDefault();
		if (model is null)
		{
			return null;
		}

		IReadOnlyCollection<UserExternalAccountModel> externalAccounts = [.. await reader.ReadAsync<UserExternalAccountModel>()];
		return model with { ExternalAccounts = externalAccounts };
	}

	private async Task<UserModel?> LoadUserFieldsModelAsync(
		string sql,
		object parameters,
		CancellationToken cancellationToken)
	{
		if (postgreSqlTransaction.Connection is { } transactionConnection)
		{
			using SqlMapper.GridReader transactionReader = await transactionConnection.QueryMultipleAsync(
				new CommandDefinition(sql, parameters, postgreSqlTransaction.Transaction, cancellationToken: cancellationToken));
			IEnumerable<UserModel> transactionModels = await transactionReader.ReadAsync<UserModel>();
			return transactionModels.SingleOrDefault();
		}

		await using NpgsqlConnection connection = dataSource.CreateConnection();
		using SqlMapper.GridReader reader = await connection.QueryMultipleAsync(
			new CommandDefinition(sql, parameters, cancellationToken: cancellationToken));
		IEnumerable<UserModel> userModels = await reader.ReadAsync<UserModel>();
		return userModels.SingleOrDefault();
	}

	private async Task<User?> FindByCachedOrSqlAsync(
		UserModel? cachedModel,
		string sql,
		object parameters,
		CancellationToken cancellationToken)
	{
		if (cachedModel is not null)
		{
			return UserMapper.ToDomain(cachedModel);
		}

		return await FindBySqlAsync(sql, parameters, cancellationToken);
	}
}
