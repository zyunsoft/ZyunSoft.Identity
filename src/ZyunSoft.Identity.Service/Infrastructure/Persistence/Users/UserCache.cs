using System.Globalization;

using Microsoft.Extensions.Options;

using StackExchange.Redis;

using ZyunSoft.Identity.Service.Domain.Shared.Enums;
using ZyunSoft.Identity.Service.Infrastructure.Cache;
using ZyunSoft.Identity.Service.Infrastructure.Persistence.Users.Models;

namespace ZyunSoft.Identity.Service.Infrastructure.Persistence.Users;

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
		return GetModelAsync(ComposeIdKey(id));
	}

	/// <summary>
	/// Знаходить модель користувача за зовнішнім UUID.
	/// </summary>
	/// <param name="externalId">Зовнішній UUID ідентифікатор користувача.</param>
	/// <returns>Модель користувача або null.</returns>
	internal Task<UserModel?> FindByExternalIdAsync(Guid externalId)
	{
		return GetModelByAliasAsync(ComposeExternalIdKey(externalId), "users:id:");
	}

	/// <summary>
	/// Знаходить модель користувача за нікнеймом.
	/// </summary>
	/// <param name="nickname">Нікнейм користувача.</param>
	/// <returns>Модель користувача або null.</returns>
	internal Task<UserModel?> FindByNicknameAsync(string nickname)
	{
		return GetModelByAliasAsync(ComposeNicknameKey(nickname), "users:id:");
	}

	/// <summary>
	/// Знаходить модель користувача за зовнішнім акаунтом.
	/// </summary>
	/// <param name="provider">Провайдер зовнішнього акаунта.</param>
	/// <param name="providerId">Ідентифікатор користувача у провайдера.</param>
	/// <returns>Модель користувача або null.</returns>
	internal Task<UserModel?> FindByProviderAsync(Provider provider, string providerId)
	{
		return GetModelByAliasAsync(ComposeProviderKey(provider, providerId), "users:id:");
	}

	/// <summary>
	/// Зберігає користувача у кеші.
	/// </summary>
	/// <param name="model">Модель користувача.</param>
	/// <returns>Завдання збереження.</returns>
	internal async Task StoreAsync(UserModel model)
	{
		ArgumentNullException.ThrowIfNull(model);

		await StoreEntityAsync(model);
	}

	private string ComposeIdKey(long id)
	{
		return ComposeKey("users:id:") + id.ToString(CultureInfo.InvariantCulture);
	}

	private string ComposeExternalIdKey(Guid externalId)
	{
		return ComposeKey($"users:external-id:{externalId:D}".ToLowerInvariant());
	}

	private string ComposeNicknameKey(string nickname)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(nickname);

		return ComposeKey($"users:nickname:{nickname.Trim().ToLowerInvariant()}");
	}

	private string ComposeProviderKey(Provider provider, string providerId)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(providerId);

		return ComposeKey($"users:provider:{(long)provider}:{providerId.Trim()}");
	}

	protected override string? GetAliasValue(UserModel model)
	{
		ArgumentNullException.ThrowIfNull(model);

		return model.Id.ToString(CultureInfo.InvariantCulture);
	}

	protected override IEnumerable<string> GetAliases(UserModel model)
	{
		ArgumentNullException.ThrowIfNull(model);

		return [
			ComposeExternalIdKey(model.ExternalId),
			ComposeNicknameKey(model.Nickname),
			.. model.ExternalAccounts.Select(account => ComposeProviderKey((Provider)account.Provider, account.ProviderId))];
	}

	protected override string GetModelKey(UserModel model)
	{
		ArgumentNullException.ThrowIfNull(model);

		return ComposeIdKey(model.Id);
	}
}
