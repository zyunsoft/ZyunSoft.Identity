using System.Globalization;

using Microsoft.Extensions.Options;

using StackExchange.Redis;

using ZyunSoft.Identity.Service.Domain.Shared.Enums;
using ZyunSoft.Identity.Service.Infrastructure.Cache;
using ZyunSoft.Identity.Service.Infrastructure.Persistence.Tables.Users.Models;

namespace ZyunSoft.Identity.Service.Infrastructure.Persistence.Tables.Users;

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
	/// Знаходить модель користувача за зовнішнім акаунтом.
	/// </summary>
	/// <param name="provider">Провайдер зовнішнього акаунта.</param>
	/// <param name="providerId">Ідентифікатор користувача у провайдера.</param>
	/// <returns>Модель користувача або null.</returns>
	internal Task<UserModel?> FindByProviderAsync(Provider provider, string providerId)
	{
		var providerKey = BuildUsersProviderKey(provider, providerId);

		return GetModelByAliasAsync(providerKey, "users:id:");
	}

	/// <summary>
	/// Зберігає користувача у кеші.
	/// </summary>
	/// <param name="model">Модель користувача.</param>
	/// <param name="previousModel">Попередня модель користувача.</param>
	/// <returns>Завдання збереження.</returns>
	internal async Task StoreAsync(UserModel model, UserModel? previousModel = null)
	{
		ArgumentNullException.ThrowIfNull(model);

		var idKey = BuildUsersIdKey(model.Id);
		var externalIdKey = BuildUsersExternalIdKey(model.ExternalId);
		var nicknameKey = BuildUsersNicknameKey(model.Nickname);
		IEnumerable<string> providerKeys = BuildUsersProviderKeys(model);

		if (previousModel is not null)
		{
			await Task.WhenAll(
				DeleteIfChangedAsync(previousModel.ExternalId, model.ExternalId, BuildUsersExternalIdKey),
				DeleteIfChangedAsync(previousModel.Nickname, model.Nickname, BuildUsersNicknameKey),
				DeleteProviderAliasesAsync(previousModel.ExternalAccounts, model.ExternalAccounts));
		}

		await Task.WhenAll(
			StoreModelAsync(idKey, model),
			StoreAliasAsync(externalIdKey, model.Id),
			StoreAliasAsync(nicknameKey, model.Id),
			StoreProviderAliasesAsync(providerKeys, model.Id));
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

	private string BuildUsersProviderKey(Provider provider, string providerId)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(providerId);

		return ComposeKey($"users:provider:{(long)provider}:{providerId.Trim()}");
	}

	private IEnumerable<string> BuildUsersProviderKeys(UserModel model)
	{
		return model.ExternalAccounts.Select(account => BuildUsersProviderKey((Provider)account.Provider, account.ProviderId));
	}

	private async Task DeleteIfChangedAsync<T>(
		T previousValue,
		T currentValue,
		Func<T, string> keyFactory)
	{
		if (EqualityComparer<T>.Default.Equals(previousValue, currentValue))
		{
			return;
		}

		await RemoveKeyAsync(keyFactory(previousValue));
	}

	private async Task DeleteProviderAliasesAsync(
		IReadOnlyCollection<UserExternalAccountModel> previousExternalAccounts,
		IReadOnlyCollection<UserExternalAccountModel> currentExternalAccounts)
	{
		HashSet<UserProviderKey> currentKeys = [.. currentExternalAccounts.Select(ToProviderKey)];

		foreach (UserExternalAccountModel account in previousExternalAccounts)
		{
			UserProviderKey previousKey = ToProviderKey(account);
			if (currentKeys.Contains(previousKey))
			{
				continue;
			}

			await RemoveKeyAsync(BuildUsersProviderKey((Provider)previousKey.Provider, previousKey.ProviderId));
		}
	}

	private async Task StoreProviderAliasesAsync(IEnumerable<string> providerKeys, long userId)
	{
		await Task.WhenAll(providerKeys.Select(providerKey => StoreAliasAsync(providerKey, userId)));
	}

	private static UserProviderKey ToProviderKey(UserExternalAccountModel account)
	{
		return new UserProviderKey(account.Provider, account.ProviderId);
	}

	private readonly record struct UserProviderKey(long Provider, string ProviderId);
}
