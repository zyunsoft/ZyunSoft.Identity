using System.Text.Json;

using Microsoft.Extensions.Options;

using StackExchange.Redis;

namespace ZyunSoft.Identity.Service.Infrastructure.Cache;

/// <summary>
/// Базовий Redis-кеш для сутностей з JSON-моделлю.
/// </summary>
/// <typeparam name="TModel">Тип моделі, яку кешуємо.</typeparam>
internal abstract class RedisCache<TModel>(
	IConnectionMultiplexer connectionMultiplexer,
	IOptions<CacheOptions> cacheOptions)
{
	protected static readonly JsonSerializerOptions JsonSerializerOptions = new(JsonSerializerDefaults.Web);
	private const string AliasesSuffix = ":aliases";

	private const string GetModelByAliasScript = """
		local alias = redis.call('GET', KEYS[1])
		if not alias then
			return nil
		end

		return redis.call('GET', ARGV[1] .. alias)
		""";

	private readonly IDatabase database = connectionMultiplexer.GetDatabase();
	private readonly CacheOptions options = cacheOptions.Value;

	/// <summary>
	/// Отримує модель з кешу.
	/// </summary>
	/// <param name="key">Повний ключ кешу.</param>
	/// <returns>Модель або null.</returns>
	protected async Task<TModel?> GetModelAsync(string key)
	{
		try
		{
			RedisValue value = await database.StringGetAsync(key);

			return value.IsNullOrEmpty
				? default
				: JsonSerializer.Deserialize<TModel>(value.ToString(), JsonSerializerOptions);
		}
		catch (RedisException)
		{
			return default;
		}
	}

	/// <summary>
	/// Отримує модель через alias-ключ.
	/// </summary>
	/// <param name="aliasKey">Повний alias-ключ.</param>
	/// <param name="modelKeyPrefix">Префікс ключа головного запису.</param>
	/// <returns>Модель або null.</returns>
	protected async Task<TModel?> GetModelByAliasAsync(string aliasKey, string modelKeyPrefix)
	{
		ArgumentNullException.ThrowIfNull(modelKeyPrefix);
		var composedModelKeyPrefix = ComposeKey(modelKeyPrefix);

		try
		{
			RedisResult result = await database.ScriptEvaluateAsync(
				GetModelByAliasScript,
				[aliasKey],
				[composedModelKeyPrefix]);

			if (result.IsNull)
			{
				return default;
			}

			var json = result.ToString();
			return string.IsNullOrEmpty(json)
				? default
				: JsonSerializer.Deserialize<TModel>(json, JsonSerializerOptions);
		}
		catch (RedisException)
		{
			return default;
		}
	}

	/// <summary>
	/// Отримує список alias-ключів, прив'язаних до моделі.
	/// </summary>
	/// <param name="modelKey">Повний ключ моделі.</param>
	/// <returns>Список alias-ключів.</returns>
	protected async Task<IReadOnlyCollection<string>> GetAliasesAsync(string modelKey)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(modelKey);

		try
		{
			RedisValue[] aliases = await database.SetMembersAsync(RedisCache<TModel>.ComposeAliasesKey(modelKey));
			return [.. aliases
				.Where(alias => !alias.IsNullOrEmpty)
				.Select(alias => alias.ToString())
				.Where(alias => !string.IsNullOrWhiteSpace(alias))];
		}
		catch (RedisException)
		{
			return [];
		}
	}

	/// <summary>
	/// Зберігає модель у кеші.
	/// </summary>
	/// <param name="key">Повний ключ кешу.</param>
	/// <param name="model">Модель.</param>
	/// <param name="timeToLive">Час життя значення в кеші.</param>
	protected async Task StoreModelAsync(string key, TModel model, TimeSpan? timeToLive = null)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(key);
		ArgumentNullException.ThrowIfNull(model);

		var aliasValue = GetAliasValue(model);
		string[] aliases = [.. GetAliases(model)
			.Where(alias => !string.IsNullOrWhiteSpace(alias))
			.Select(alias => alias.Trim())
			.Distinct(StringComparer.Ordinal)];

		try
		{
			var json = JsonSerializer.Serialize(model, JsonSerializerOptions);
			TimeSpan effectiveTimeToLive = timeToLive ?? options.TimeToLive;
			_ = await database.StringSetAsync(key, json, effectiveTimeToLive);

			if (aliases.Length == 0)
			{
				return;
			}

			if (string.IsNullOrWhiteSpace(aliasValue))
			{
				return;
			}

			IReadOnlyCollection<string> previousAliases = await GetAliasesAsync(key);
			string[] staleAliases = [.. previousAliases.Except(aliases, StringComparer.Ordinal)];

			await Task.WhenAll(
				RemoveKeysAsync(staleAliases),
				StoreAliasMappingsAsync(aliases, aliasValue, effectiveTimeToLive),
				StoreAliasIndexAsync(key, aliases, effectiveTimeToLive));
		}
		catch (RedisException)
		{
		}
	}

	/// <summary>
	/// Зберігає модель у кеші за її ключем.
	/// </summary>
	/// <param name="model">Модель.</param>
	/// <param name="timeToLive">Час життя значення в кеші.</param>
	protected Task StoreEntityAsync(TModel model, TimeSpan? timeToLive = null)
	{
		ArgumentNullException.ThrowIfNull(model);

		return StoreModelAsync(GetModelKey(model), model, timeToLive);
	}

	/// <summary>
	/// Видаляє модель і всі alias-и, які на неї вказують.
	/// </summary>
	/// <param name="key">Повний ключ моделі.</param>
	protected async Task RemoveModelAsync(string key)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(key);

		try
		{
			IReadOnlyCollection<string> aliases = await GetAliasesAsync(key);
			await Task.WhenAll(
				RemoveKeysAsync(aliases),
				RemoveKeyAsync(key),
				RemoveKeyAsync(RedisCache<TModel>.ComposeAliasesKey(key)));
		}
		catch (RedisException)
		{
		}
	}

	/// <summary>
	/// Видаляє модель з кешу за її ключем.
	/// </summary>
	/// <param name="model">Модель.</param>
	protected Task RemoveEntityAsync(TModel model)
	{
		ArgumentNullException.ThrowIfNull(model);

		return RemoveModelAsync(GetModelKey(model));
	}

	/// <summary>
	/// Видаляє ключ з кешу.
	/// </summary>
	/// <param name="key">Повний ключ кешу.</param>
	protected async Task RemoveKeyAsync(string key)
	{
		try
		{
			_ = await database.KeyDeleteAsync(key);
		}
		catch (RedisException)
		{
		}
	}

	/// <summary>
	/// Формує повний ключ кешу.
	/// </summary>
	/// <param name="key">Локальний ключ.</param>
	/// <returns>Повний ключ.</returns>
	protected string ComposeKey(string key)
	{
		return options.ComposeKey(key);
	}

	/// <summary>
	/// Повертає значення, на яке повинні вказувати alias-и для моделі.
	/// </summary>
	/// <param name="model">Модель.</param>
	/// <returns>Значення alias-ів або null, якщо alias-и не використовуються.</returns>
	protected virtual string? GetAliasValue(TModel model)
	{
		return null;
	}

	/// <summary>
	/// Повертає alias-и для моделі.
	/// </summary>
	/// <param name="model">Модель.</param>
	/// <returns>Alias-и або порожню послідовність.</returns>
	protected virtual IEnumerable<string> GetAliases(TModel model)
	{
		ArgumentNullException.ThrowIfNull(model);
		return [];
	}

	/// <summary>
	/// Формує ключ моделі в кеші.
	/// </summary>
	/// <param name="model">Модель.</param>
	/// <returns>Повний ключ моделі.</returns>
	protected abstract string GetModelKey(TModel model);

	private async Task StoreAliasMappingsAsync(
		string[] aliases,
		string aliasValue,
		TimeSpan timeToLive)
	{
		try
		{
			_ = await Task.WhenAll(aliases.Select(alias =>
				database.StringSetAsync(alias, aliasValue, timeToLive)));
		}
		catch (RedisException)
		{
		}
	}

	private async Task StoreAliasIndexAsync(
		string modelKey,
		string[] aliases,
		TimeSpan timeToLive)
	{
		try
		{
			RedisKey aliasesKey = RedisCache<TModel>.ComposeAliasesKey(modelKey);
			_ = await database.KeyDeleteAsync(aliasesKey);

			foreach (var alias in aliases)
			{
				_ = await database.SetAddAsync(aliasesKey, alias);
			}

			if (aliases.Length > 0)
			{
				_ = await database.KeyExpireAsync(aliasesKey, timeToLive);
			}
		}
		catch (RedisException)
		{
		}
	}

	private async Task RemoveKeysAsync(IEnumerable<string> keys)
	{
		ArgumentNullException.ThrowIfNull(keys);

		await Task.WhenAll(keys.Select(RemoveKeyAsync));
	}

	private static string ComposeAliasesKey(string modelKey)
	{
		return $"{modelKey.Trim()}{AliasesSuffix}";
	}
}
