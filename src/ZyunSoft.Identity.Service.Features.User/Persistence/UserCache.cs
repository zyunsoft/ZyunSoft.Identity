using System.Globalization;
using System.Text.Json;

using Microsoft.Extensions.Options;

using StackExchange.Redis;

using ZyunSoft.Identity.Service.Platform.Cache;
using ZyunSoft.Identity.Service.Platform.Cache.Redis;
using ZyunSoft.Identity.Service.SharedKernel.Enums;

namespace ZyunSoft.Identity.Service.Features.User.Persistence;

/// <summary>
/// Кеш для користувачів.
/// </summary>
internal sealed class UserCache(
	IConnectionMultiplexer connectionMultiplexer,
	JsonSerializerOptions jsonSerializerOptions,
	IOptions<CacheOptions> cacheOptions)
	: RedisCache<UserModel>(connectionMultiplexer, jsonSerializerOptions, cacheOptions)
{
	/// <summary>
	/// Знаходить модель користувача за внутрішнім ідентифікатором.
	/// </summary>
	/// <param name="id">Внутрішній ідентифікатор користувача.</param>
	/// <param name="cancellationToken">Токен скасування операції.</param>
	/// <returns>Модель користувача або null.</returns>
	internal Task<UserModel?> FindByIdAsync(long id, CancellationToken cancellationToken = default)
	{
		return GetModelAsync(ComposeIdKey(id), cancellationToken);
	}

	/// <summary>
	/// Знаходить модель користувача за зовнішнім UUID.
	/// </summary>
	/// <param name="externalId">Зовнішній UUID ідентифікатор користувача.</param>
	/// <param name="cancellationToken">Токен скасування операції.</param>
	/// <returns>Модель користувача або null.</returns>
	internal Task<UserModel?> FindByExternalIdAsync(Guid externalId, CancellationToken cancellationToken = default)
	{
		return GetModelByAliasAsync(ComposeExternalIdKey(externalId), "users:id:", cancellationToken);
	}

	/// <summary>
	/// Знаходить модель користувача за нікнеймом.
	/// </summary>
	/// <param name="nickname">Нікнейм користувача.</param>
	/// <param name="cancellationToken">Токен скасування операції.</param>
	/// <returns>Модель користувача або null.</returns>
	internal Task<UserModel?> FindByNicknameAsync(string nickname, CancellationToken cancellationToken = default)
	{
		return GetModelByAliasAsync(ComposeNicknameKey(nickname), "users:id:", cancellationToken);
	}

	/// <summary>
	/// Знаходить модель користувача за зовнішнім акаунтом.
	/// </summary>
	/// <param name="provider">Провайдер зовнішнього акаунта.</param>
	/// <param name="providerId">Ідентифікатор користувача у провайдера.</param>
	/// <param name="cancellationToken">Токен скасування операції.</param>
	/// <returns>Модель користувача або null.</returns>
	internal Task<UserModel?> FindByProviderAsync(
		Provider provider,
		string providerId,
		CancellationToken cancellationToken = default)
	{
		return GetModelByAliasAsync(ComposeProviderKey(provider, providerId), "users:id:", cancellationToken);
	}

	/// <summary>
	/// Зберігає користувача у кеші.
	/// </summary>
	/// <param name="model">Модель користувача.</param>
	/// <param name="cancellationToken">Токен скасування операції.</param>
	/// <returns>Завдання збереження.</returns>
	internal async Task StoreAsync(UserModel model, CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(model);

		await StoreEntityAsync(model, cancellationToken: cancellationToken);
	}

	/// <summary>
	/// Видаляє користувача та всі його alias-ключі з кешу.
	/// </summary>
	/// <param name="id">Внутрішній ідентифікатор користувача.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Завдання видалення.</returns>
	internal Task RemoveByIdAsync(long id, CancellationToken cancellationToken = default)
	{
		return RemoveModelAsync(ComposeIdKey(id), cancellationToken);
	}

	/// <summary>
	/// Перевіряє, чи збігаються поля користувача.
	/// </summary>
	/// <param name="left">Модель з БД.</param>
	/// <param name="right">Дані для збереження.</param>
	/// <returns>true, якщо поля однакові.</returns>
	internal static bool AreUserFieldsEqual(UserModel left, UserDataModel right)
	{
		ArgumentNullException.ThrowIfNull(left);
		ArgumentNullException.ThrowIfNull(right);

		return left.ExternalId == right.ExternalId
			&& string.Equals(left.Nickname, right.Nickname, StringComparison.Ordinal)
			&& left.Permissions == right.Permissions
			&& string.Equals(left.TotpSecret, right.TotpSecret, StringComparison.Ordinal);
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
