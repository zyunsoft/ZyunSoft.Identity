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
	/// <param name="modelKeyFactory">Фабрика ключа головного запису.</param>
	/// <returns>Модель або null.</returns>
	protected async Task<TModel?> GetModelByAliasAsync(string aliasKey, Func<long, string> modelKeyFactory)
	{
		ArgumentNullException.ThrowIfNull(modelKeyFactory);

		var aliasValue = await GetAliasAsync(aliasKey);
		if (aliasValue is null)
		{
			return default;
		}

		var modelKey = modelKeyFactory(aliasValue.Value);
		return await GetModelAsync(modelKey);
	}

	/// <summary>
	/// Отримує alias-значення з кешу.
	/// </summary>
	/// <param name="key">Повний ключ кешу.</param>
	/// <returns>Ідентифікатор головного запису або null.</returns>
	protected async Task<long?> GetAliasAsync(string key)
	{
		try
		{
			RedisValue value = await database.StringGetAsync(key);

			return long.TryParse(value.ToString(), CultureInfo.InvariantCulture, out var id)
				? id
				: null;
		}
		catch (RedisException)
		{
			return null;
		}
	}

	/// <summary>
	/// Зберігає модель у кеші.
	/// </summary>
	/// <param name="key">Повний ключ кешу.</param>
	/// <param name="model">Модель.</param>
	protected async Task StoreModelAsync(string key, TModel model)
	{
		ArgumentNullException.ThrowIfNull(model);

		try
		{
			var json = JsonSerializer.Serialize(model, JsonSerializerOptions);
			_ = await database.StringSetAsync(key, json, options.TimeToLive);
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
	protected async Task StoreAliasAsync(string key, long value)
	{
		try
		{
			_ = await database.StringSetAsync(
				key,
				value.ToString(CultureInfo.InvariantCulture),
				options.TimeToLive);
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
