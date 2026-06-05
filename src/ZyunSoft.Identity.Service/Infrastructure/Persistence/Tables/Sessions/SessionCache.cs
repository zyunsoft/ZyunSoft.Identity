using Microsoft.Extensions.Options;

using StackExchange.Redis;

using ZyunSoft.Identity.Service.Infrastructure.Cache;

namespace ZyunSoft.Identity.Service.Infrastructure.Persistence.Tables.Sessions;

/// <summary>
/// Кеш для сесій.
/// </summary>
internal sealed class SessionCache(
	IConnectionMultiplexer connectionMultiplexer,
	IOptions<CacheOptions> cacheOptions)
	: RedisCache<SessionModel>(connectionMultiplexer, cacheOptions)
{
	/// <summary>
	/// Знаходить модель сесії за ідентифікатором.
	/// </summary>
	/// <param name="id">Ідентифікатор сесії.</param>
	/// <returns>Модель сесії або null.</returns>
	internal Task<SessionModel?> FindByIdAsync(Guid id)
	{
		var idKey = BuildSessionsIdKey(id);

		return GetModelAsync(idKey);
	}

	/// <summary>
	/// Зберігає сесію у кеші.
	/// </summary>
	/// <param name="model">Модель сесії.</param>
	/// <returns>Завдання збереження.</returns>
	internal async Task StoreAsync(SessionModel model)
	{
		ArgumentNullException.ThrowIfNull(model);

		var idKey = BuildSessionsIdKey(model.Id);
		TimeSpan timeToLive = model.ExpiresAt - DateTimeOffset.UtcNow;

		if (timeToLive <= TimeSpan.Zero)
		{
			await RemoveKeyAsync(idKey);
			return;
		}

		await StoreModelAsync(idKey, model, timeToLive);
	}

	/// <summary>
	/// Видаляє модель сесії з кешу за ідентифікатором.
	/// </summary>
	/// <param name="id">Ідентифікатор сесії.</param>
	/// <returns>Завдання видалення.</returns>
	internal Task RemoveByIdAsync(Guid id)
	{
		var idKey = BuildSessionsIdKey(id);

		return RemoveKeyAsync(idKey);
	}

	private string BuildSessionsIdKey(Guid id)
	{
		return ComposeKey($"sessions:id:{id:D}".ToLowerInvariant());
	}
}
