using System.Text.Json;

using Microsoft.Extensions.Options;

using StackExchange.Redis;

using ZyunSoft.Identity.Service.Platform.Cache;
using ZyunSoft.Identity.Service.Platform.Cache.Redis;

namespace ZyunSoft.Identity.Service.Features.Session.Persistence;

/// <summary>
/// Кеш для сесій.
/// </summary>
internal sealed class SessionCache(
	IConnectionMultiplexer connectionMultiplexer,
	JsonSerializerOptions jsonSerializerOptions,
	IOptions<CacheOptions> cacheOptions)
	: RedisCache<SessionModel>(connectionMultiplexer, jsonSerializerOptions, cacheOptions)
{
	/// <summary>
	/// Знаходить модель сесії за ідентифікатором.
	/// </summary>
	/// <param name="id">Ідентифікатор сесії.</param>
	/// <param name="cancellationToken">Токен скасування операції.</param>
	/// <returns>Модель сесії або null.</returns>
	internal Task<SessionModel?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default)
	{
		return GetModelAsync(ComposeIdKey(id), cancellationToken);
	}

	/// <summary>
	/// Зберігає сесію у кеші.
	/// </summary>
	/// <param name="model">Модель сесії.</param>
	/// <param name="cancellationToken">Токен скасування операції.</param>
	/// <returns>Завдання збереження.</returns>
	internal async Task StoreAsync(SessionModel model, CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(model);

		TimeSpan timeToLive = model.ExpiresAt - DateTimeOffset.UtcNow;

		if (timeToLive <= TimeSpan.Zero)
		{
			await RemoveEntityAsync(model, cancellationToken);
			return;
		}

		await StoreEntityAsync(model, timeToLive, cancellationToken);
	}

	/// <summary>
	/// Видаляє модель сесії з кешу за ідентифікатором.
	/// </summary>
	/// <param name="id">Ідентифікатор сесії.</param>
	/// <param name="cancellationToken">Токен скасування операції.</param>
	/// <returns>Завдання видалення.</returns>
	internal Task RemoveByIdAsync(Guid id, CancellationToken cancellationToken = default)
	{
		return RemoveKeyAsync(ComposeIdKey(id), cancellationToken);
	}

	private string ComposeIdKey(Guid id)
	{
		return ComposeKey($"sessions:id:{id:D}".ToLowerInvariant());
	}

	protected override string GetModelKey(SessionModel model)
	{
		ArgumentNullException.ThrowIfNull(model);

		return ComposeIdKey(model.Id);
	}
}
