using System.Globalization;
using System.Text.Json;

using Microsoft.Extensions.Options;

using StackExchange.Redis;

namespace ZyunSoft.Identity.Service.Infrastructure.Data.Shared;

/// <summary>
/// Базовий Redis-кеш для сутностей з JSON-моделлю.
/// </summary>
/// <typeparam name="TModel">Тип моделі, яку кешуємо.</typeparam>
internal abstract class RedisCache<TModel>(
	IConnectionMultiplexer connectionMultiplexer,
	IOptions<CacheOptions> cacheOptions)
{
	protected static readonly JsonSerializerOptions JsonSerializerOptions = new(JsonSerializerDefaults.Web);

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
	/// Зберігає модель у кеші.
	/// </summary>
	/// <param name="key">Повний ключ кешу.</param>
	/// <param name="model">Модель.</param>
	/// <param name="timeToLive">Час життя значення в кеші.</param>
	protected async Task StoreModelAsync(string key, TModel model, TimeSpan? timeToLive = null)
	{
		ArgumentNullException.ThrowIfNull(model);

		try
		{
			var json = JsonSerializer.Serialize(model, JsonSerializerOptions);
			_ = await database.StringSetAsync(key, json, timeToLive ?? options.TimeToLive);
		}
		catch (RedisException)
		{
		}
	}

	/// <summary>
	/// Зберігає alias-значення у кеші.
	/// </summary>
	/// <param name="key">Повний ключ кешу.</param>
	/// <param name="value">Ідентифікатор головного запису.</param>
	/// <param name="timeToLive">Час життя значення в кеші.</param>
	protected async Task StoreAliasAsync(string key, long value, TimeSpan? timeToLive = null)
	{
		try
		{
			_ = await database.StringSetAsync(
				key,
				value.ToString(CultureInfo.InvariantCulture),
				timeToLive ?? options.TimeToLive);
		}
		catch (RedisException)
		{
		}
	}

	/// <summary>
	/// Зберігає alias-значення GUID у кеші.
	/// </summary>
	/// <param name="key">Повний ключ кешу.</param>
	/// <param name="value">GUID головного запису.</param>
	/// <param name="timeToLive">Час життя значення в кеші.</param>
	protected async Task StoreAliasAsync(string key, Guid value, TimeSpan? timeToLive = null)
	{
		try
		{
			_ = await database.StringSetAsync(
				key,
				value.ToString("D"),
				timeToLive ?? options.TimeToLive);
		}
		catch (RedisException)
		{
		}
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
}
