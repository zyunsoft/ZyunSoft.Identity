using System.Globalization;

using Microsoft.Extensions.Options;

using StackExchange.Redis;

using ZyunSoft.Identity.Service.Infrastructure.Data.Shared;

namespace ZyunSoft.Identity.Service.Infrastructure.Data.Tables.Users;

/// <summary>
/// Кеш для користувачів.
/// </summary>
internal sealed class UserCache(
	IConnectionMultiplexer connectionMultiplexer,
	IOptions<CacheOptions> cacheOptions)
	: RedisCache<UserModel>(connectionMultiplexer, cacheOptions)
{
	/// <summary>
	/// Знаходить модель користувача за внутрішнім ідентифікатором.
	/// </summary>
	/// <param name="id">Внутрішній ідентифікатор користувача.</param>
	/// <returns>Модель користувача або null.</returns>
	internal Task<UserModel?> FindByIdAsync(long id)
	{
		var idKey = BuildUsersIdKey(id);

		return GetModelAsync(idKey);
	}

	/// <summary>
	/// Знаходить модель користувача за зовнішнім UUID.
	/// </summary>
	/// <param name="externalId">Зовнішній UUID ідентифікатор користувача.</param>
	/// <returns>Модель користувача або null.</returns>
	internal Task<UserModel?> FindByExternalIdAsync(Guid externalId)
	{
		var externalIdKey = BuildUsersExternalIdKey(externalId);

		return GetModelByAliasAsync(externalIdKey, "users:id:");
	}

	/// <summary>
	/// Знаходить модель користувача за нікнеймом.
	/// </summary>
	/// <param name="nickname">Нікнейм користувача.</param>
	/// <returns>Модель користувача або null.</returns>
	internal Task<UserModel?> FindByNicknameAsync(string nickname)
	{
		var nicknameKey = BuildUsersNicknameKey(nickname);

		return GetModelByAliasAsync(nicknameKey, "users:id:");
	}

	/// <summary>
	/// Зберігає користувача у кеші.
	/// </summary>
	/// <param name="model">Модель користувача.</param>
	/// <returns>Завдання збереження.</returns>
	internal async Task StoreAsync(UserModel model)
	{
		ArgumentNullException.ThrowIfNull(model);

		var idKey = BuildUsersIdKey(model.Id);
		var externalIdKey = BuildUsersExternalIdKey(model.ExternalId);
		var nicknameKey = BuildUsersNicknameKey(model.Nickname);

		await Task.WhenAll(
			StoreModelAsync(idKey, model),
			StoreAliasAsync(externalIdKey, model.Id),
			StoreAliasAsync(nicknameKey, model.Id));
	}

	private string BuildUsersIdKey(long id)
	{
		return ComposeKey("users:id:") + id.ToString(CultureInfo.InvariantCulture);
	}

	private string BuildUsersExternalIdKey(Guid externalId)
	{
		return ComposeKey($"users:external-id:{externalId:D}".ToLowerInvariant());
	}

	private string BuildUsersNicknameKey(string nickname)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(nickname);

		return ComposeKey($"users:nickname:{nickname.Trim().ToLowerInvariant()}");
	}
}
