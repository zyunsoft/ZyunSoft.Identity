using Dapper;

using Npgsql;

using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.Nickname;
using ZyunSoft.Identity.Service.Domain.User;
using ZyunSoft.Identity.Service.Domain.User.Exceptions;
using ZyunSoft.Identity.Service.Domain.User.ValueObjects.UserExternalId;
using ZyunSoft.Identity.Service.Domain.User.ValueObjects.UserId;
using ZyunSoft.Identity.Service.Infrastructure.Data.Shared;

namespace ZyunSoft.Identity.Service.Infrastructure.Data.Tables.Users;

/// <summary>
/// Persistence-реалізація для користувачів.
/// </summary>
internal sealed class UserPersistence(
	DatabaseConnectionFactory connectionFactory,
	UserCache userCache) : UserRepository
{
	private const string SelectByIdSql = """
		SELECT
			id AS Id,
			external_id AS ExternalId,
			nickname AS Nickname,
			permissions AS Permissions
		FROM users
		WHERE id = @Id;
		""";

	private const string SelectByExternalIdSql = """
		SELECT
			id AS Id,
			external_id AS ExternalId,
			nickname AS Nickname,
			permissions AS Permissions
		FROM users
		WHERE external_id = @ExternalId;
		""";

	private const string SelectByNicknameSql = """
		SELECT
			id AS Id,
			external_id AS ExternalId,
			nickname AS Nickname,
			permissions AS Permissions
		FROM users
		WHERE nickname = @Nickname;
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
	public override async Task<UserAggregate> GetByIdAsync(UserId id)
	{
		ArgumentNullException.ThrowIfNull(id);

		return await GetByCachedOrSqlAsync(
			await userCache.FindByIdAsync(id.Value),
			SelectByIdSql,
			new { Id = id.Value });
	}

	/// <inheritdoc />
	public override async Task<UserAggregate> GetByExternalIdAsync(UserExternalId externalId)
	{
		ArgumentNullException.ThrowIfNull(externalId);

		return await GetByCachedOrSqlAsync(
			await userCache.FindByExternalIdAsync(externalId.Value),
			SelectByExternalIdSql,
			new { ExternalId = externalId.Value });
	}

	/// <inheritdoc />
	public override async Task<UserAggregate> GetByNicknameAsync(NicknameValueObject nickname)
	{
		ArgumentNullException.ThrowIfNull(nickname);

		return await GetByCachedOrSqlAsync(
			await userCache.FindByNicknameAsync(nickname.Value),
			SelectByNicknameSql,
			new { Nickname = nickname.Value });
	}

	/// <inheritdoc />
	public override async Task SaveAsync(UserAggregate user)
	{
		ArgumentNullException.ThrowIfNull(user);

		UserModel model = UserMapper.ToModel(user);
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

			UserModel persistedModel = model with { Id = generatedId };
			await userCache.StoreAsync(persistedModel);
			return;
		}

		_ = await connection.ExecuteAsync(
			InsertWithIdSql,
			model);

		await userCache.StoreAsync(model);
	}

	private async Task<bool> ShouldSaveAsync(UserModel model)
	{
		ArgumentNullException.ThrowIfNull(model);

		if (model.Id == 0)
		{
			return true;
		}

		UserModel? cachedModel = await userCache.FindByIdAsync(model.Id);
		return cachedModel is null || cachedModel != model;
	}

	private async Task<UserAggregate> GetBySqlAsync(string sql, object parameters)
	{
		await using NpgsqlConnection connection = connectionFactory.CreateConnection();
		UserModel? model = await connection.QuerySingleOrDefaultAsync<UserModel>(sql, parameters) ?? throw new UserNotFoundException();
		await userCache.StoreAsync(model);

		return UserMapper.ToDomain(model);
	}

	private async Task<UserAggregate> GetByCachedOrSqlAsync(UserModel? cachedModel, string sql, object parameters)
	{
		if (cachedModel is not null)
		{
			return UserMapper.ToDomain(cachedModel);
		}

		return await GetBySqlAsync(sql, parameters);
	}
}
