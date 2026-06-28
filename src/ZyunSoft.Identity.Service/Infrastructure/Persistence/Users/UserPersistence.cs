using Dapper;

using Npgsql;

using ZyunSoft.Identity.Service.Domain.Shared.Enums;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.Nickname;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.UserExternalId;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.UserId;
using ZyunSoft.Identity.Service.Domain.User;
using ZyunSoft.Identity.Service.Infrastructure.Persistence.Users.Models;
using ZyunSoft.Identity.Service.Infrastructure.Persistence.Users.Stores.ExternalAccount;

namespace ZyunSoft.Identity.Service.Infrastructure.Persistence.Users;

/// <summary>
/// Persistence-реалізація для користувачів.
/// </summary>
internal sealed class UserPersistence(
	NpgsqlDataSource dataSource,
	UserCache userCache) : UserRepository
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
			permissions AS Permissions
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
			permissions AS Permissions
		FROM users
		WHERE id = @Id;
		""";

	private const string SelectByExternalIdFieldsSql = """
		SELECT
			id AS Id,
			external_id AS ExternalId,
			nickname AS Nickname,
			permissions AS Permissions
		FROM users
		WHERE external_id = @ExternalId;
		""";

	private const string SelectByExternalIdSql = """
		SELECT
			id AS Id,
			external_id AS ExternalId,
			nickname AS Nickname,
			permissions AS Permissions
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

	private const string SelectByNicknameSql = """
		SELECT
			id AS Id,
			external_id AS ExternalId,
			nickname AS Nickname,
			permissions AS Permissions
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
			permissions AS Permissions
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

	private const string InsertSql = """
		INSERT INTO users (
			external_id,
			nickname,
			permissions
		)
		VALUES (
			@ExternalId,
			@Nickname,
			@Permissions
		)
		ON CONFLICT (external_id) DO UPDATE SET
			nickname = EXCLUDED.nickname,
			permissions = EXCLUDED.permissions
		RETURNING id;
		""";

	private const string InsertWithIdSql = """
		INSERT INTO users (
			id,
			external_id,
			nickname,
			permissions
		)
		VALUES (
			@Id,
			@ExternalId,
			@Nickname,
			@Permissions
		)
		ON CONFLICT (id) DO UPDATE SET
			external_id = EXCLUDED.external_id,
			nickname = EXCLUDED.nickname,
			permissions = EXCLUDED.permissions;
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
	public override async Task<UserId> SaveAsync(
		UserData data,
		UserId? id = null,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(data);

		UserDataModel model = UserMapper.ToDataModel(data);
		UserModel? storedModel = await LoadExistingModelAsync(model, id, cancellationToken);

		var fieldsEqual = storedModel is not null && UserCache.AreUserFieldsEqual(storedModel, model);

		await using NpgsqlConnection connection = dataSource.CreateConnection();
		await connection.OpenAsync(cancellationToken);

		await using NpgsqlTransaction transaction = await connection.BeginTransactionAsync(cancellationToken);

		UserModel savedModel = storedModel is not null && fieldsEqual
			? UserMapper.ToModel(model, storedModel.Id)
			: await UpsertUserAsync(model, id, connection, transaction, cancellationToken);

		await UserExternalAccountStore.SyncAsync(
			savedModel.Id,
			savedModel.ExternalAccounts,
			connection,
			transaction,
			cancellationToken);

		await transaction.CommitAsync(cancellationToken);

		await userCache.StoreAsync(savedModel, cancellationToken);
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
				InsertWithIdSql,
				model,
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
		await using NpgsqlConnection connection = dataSource.CreateConnection();
		using SqlMapper.GridReader reader = await connection.QueryMultipleAsync(
			new CommandDefinition(sql, parameters, cancellationToken: cancellationToken));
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
