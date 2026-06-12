using Dapper;

using Npgsql;

using ZyunSoft.Identity.Service.Domain.Shared.Enums;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.Nickname;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.UserExternalId;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.UserId;
using ZyunSoft.Identity.Service.Domain.User;
using ZyunSoft.Identity.Service.Domain.User.Exceptions;
using ZyunSoft.Identity.Service.Infrastructure.Persistence.Users.Mapping;
using ZyunSoft.Identity.Service.Infrastructure.Persistence.Users.Models;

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

	private const string DeleteExternalAccountsSql = """
		DELETE FROM user_external_accounts
		WHERE user_id = @UserId
			AND provider = @Provider
			AND provider_id = @ProviderId;
		""";

	private const string InsertExternalAccountSql = """
		INSERT INTO user_external_accounts (
			user_id,
			provider,
			provider_id
		)
		VALUES (
			@UserId,
			@Provider,
			@ProviderId
		)
		ON CONFLICT (user_id, provider, provider_id) DO NOTHING;
		""";

	/// <inheritdoc />
	public override async Task<UserAggregate> GetByIdAsync(UserIdVO id, CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(id);

		return await GetByCachedOrSqlAsync(
			await userCache.FindByIdAsync(id.Value, cancellationToken),
			SelectByIdSql,
			new { Id = id.Value },
			cancellationToken);
	}

	/// <inheritdoc />
	public override async Task<UserAggregate> GetByExternalIdAsync(
		UserExternalIdVO externalId,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(externalId);

		return await GetByCachedOrSqlAsync(
			await userCache.FindByExternalIdAsync(externalId.Value, cancellationToken),
			SelectByExternalIdSql,
			new { ExternalId = externalId.Value },
			cancellationToken);
	}

	/// <inheritdoc />
	public override async Task<UserAggregate> GetByNicknameAsync(
		NicknameVO nickname,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(nickname);

		return await GetByCachedOrSqlAsync(
			await userCache.FindByNicknameAsync(nickname.Value, cancellationToken),
			SelectByNicknameSql,
			new { Nickname = nickname.Value },
			cancellationToken);
	}

	/// <inheritdoc />
	public override async Task<bool> ExistsByNicknameAsync(
		NicknameVO nickname,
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
	public override async Task<UserAggregate> GetByProviderAsync(
		Provider provider,
		string providerId,
		CancellationToken cancellationToken = default)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(providerId);

		return await GetByCachedOrSqlAsync(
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
	public override async Task SaveAsync(UserAggregate user, CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(user);

		UserModel model = UserMapper.ToModel(user);
		UserModel? storedModel = model.Id == 0 ? null : await userCache.FindByIdAsync(model.Id, cancellationToken);
		if (storedModel is null && model.Id != 0)
		{
			storedModel = await LoadUserModelAsync(
				SelectByIdSql,
				new { model.Id },
				throwIfNotFound: false,
				cancellationToken: cancellationToken);
		}

		var fieldsEqual = storedModel is not null && AreUserFieldsEqual(storedModel, model);
		var externalAccountsEqual = storedModel is not null && AreEqualExternalAccounts(storedModel.ExternalAccounts, model.ExternalAccounts);

		if (storedModel is not null && fieldsEqual && externalAccountsEqual)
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

		if (storedModel is null || !externalAccountsEqual)
		{
			await SyncExternalAccountsAsync(connection, transaction, model, storedModel, cancellationToken);
		}

		await transaction.CommitAsync(cancellationToken);

		await userCache.StoreAsync(model, cancellationToken);
	}

	private async Task<UserAggregate> GetBySqlAsync(
		string sql,
		object parameters,
		CancellationToken cancellationToken)
	{
		UserModel model = await LoadUserModelAsync(sql, parameters, throwIfNotFound: true, cancellationToken: cancellationToken)
			?? throw new UserNotFoundException();
		await userCache.StoreAsync(model, cancellationToken);

		return UserMapper.ToDomain(model);
	}

	private async Task<UserModel?> LoadUserModelAsync(
		string sql,
		object parameters,
		bool throwIfNotFound,
		CancellationToken cancellationToken)
	{
		await using NpgsqlConnection connection = dataSource.CreateConnection();
		using SqlMapper.GridReader reader = await connection.QueryMultipleAsync(
			new CommandDefinition(sql, parameters, cancellationToken: cancellationToken));
		IEnumerable<UserModel> userModels = await reader.ReadAsync<UserModel>();
		UserModel? model = userModels.SingleOrDefault();
		if (model is null)
		{
			if (throwIfNotFound)
			{
				throw new UserNotFoundException();
			}

			return null;
		}

		IReadOnlyCollection<UserExternalAccountModel> externalAccounts = [.. await reader.ReadAsync<UserExternalAccountModel>()];
		return model with { ExternalAccounts = externalAccounts };
	}

	private async Task<UserAggregate> GetByCachedOrSqlAsync(
		UserModel? cachedModel,
		string sql,
		object parameters,
		CancellationToken cancellationToken)
	{
		if (cachedModel is not null)
		{
			return UserMapper.ToDomain(cachedModel);
		}

		return await GetBySqlAsync(sql, parameters, cancellationToken);
	}

	private static async Task SyncExternalAccountsAsync(
		NpgsqlConnection connection,
		NpgsqlTransaction transaction,
		UserModel model,
		UserModel? storedModel,
		CancellationToken cancellationToken)
	{
		UserExternalAccountModel[] currentExternalAccounts = [.. model.ExternalAccounts.Select(account => account with { UserId = model.Id })];

		IReadOnlyCollection<UserExternalAccountModel> storedExternalAccounts = storedModel?.ExternalAccounts ?? [];

		HashSet<ExternalAccountKey> currentKeys = [.. currentExternalAccounts.Select(ToExternalAccountKey)];
		HashSet<ExternalAccountKey> storedKeys = [.. storedExternalAccounts.Select(ToExternalAccountKey)];

		if (currentKeys.SetEquals(storedKeys))
		{
			return;
		}

		UserExternalAccountModel[] accountsToDelete = [.. storedExternalAccounts
			.Where(account => !currentKeys.Contains(ToExternalAccountKey(account)))
			.OrderBy(account => account.Provider)
			.ThenBy(account => account.ProviderId, StringComparer.Ordinal)];

		UserExternalAccountModel[] accountsToInsert = [.. currentExternalAccounts
			.Where(account => !storedKeys.Contains(ToExternalAccountKey(account)))
			.OrderBy(account => account.Provider)
			.ThenBy(account => account.ProviderId, StringComparer.Ordinal)];

		if (accountsToDelete.Length > 0)
		{
			_ = await connection.ExecuteAsync(
				new CommandDefinition(
					DeleteExternalAccountsSql,
					accountsToDelete,
					transaction,
					cancellationToken: cancellationToken));
		}

		if (accountsToInsert.Length > 0)
		{
			_ = await connection.ExecuteAsync(
				new CommandDefinition(
					InsertExternalAccountSql,
					accountsToInsert,
					transaction,
					cancellationToken: cancellationToken));
		}
	}

	private static bool AreUserFieldsEqual(UserModel left, UserModel right)
	{
		return left.Id == right.Id
			&& left.ExternalId == right.ExternalId
			&& string.Equals(left.Nickname, right.Nickname, StringComparison.Ordinal)
			&& left.Permissions == right.Permissions;
	}

	private static bool AreEqualExternalAccounts(
		IReadOnlyCollection<UserExternalAccountModel> left,
		IReadOnlyCollection<UserExternalAccountModel> right)
	{
		if (left.Count != right.Count)
		{
			return false;
		}

		UserExternalAccountModel[] leftOrdered = [.. left
			.OrderBy(account => account.Provider)
			.ThenBy(account => account.ProviderId, StringComparer.Ordinal)];

		UserExternalAccountModel[] rightOrdered = [.. right
			.OrderBy(account => account.Provider)
			.ThenBy(account => account.ProviderId, StringComparer.Ordinal)];

		return leftOrdered.SequenceEqual(rightOrdered);
	}

	private static ExternalAccountKey ToExternalAccountKey(UserExternalAccountModel account)
	{
		return new ExternalAccountKey(account.Provider, account.ProviderId);
	}

	private readonly record struct ExternalAccountKey(long Provider, string ProviderId);
}
