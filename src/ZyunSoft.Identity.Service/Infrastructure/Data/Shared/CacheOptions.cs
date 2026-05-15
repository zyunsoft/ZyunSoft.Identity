namespace ZyunSoft.Identity.Service.Infrastructure.Data.Shared;

/// <summary>
/// Налаштування кешу.
/// </summary>
public sealed class CacheOptions
{
	private const string DefaultKeyPrefix = "identity";
	private static readonly TimeSpan DefaultTimeToLive = TimeSpan.FromHours(1);

	/// <summary>
	/// Ім'я секції конфігурації.
	/// </summary>
	public const string SectionName = "Cache";

	/// <summary>
	/// Базовий префікс для всіх ключів кешу.
	/// </summary>
	public string KeyPrefix { get; init; } = DefaultKeyPrefix;

	/// <summary>
	/// Час життя кешованих значень.
	/// </summary>
	public TimeSpan TimeToLive { get; init; } = DefaultTimeToLive;

	/// <summary>
	/// Формує повний ключ кешу з базовим префіксом.
	/// </summary>
	/// <param name="key">Локальний ключ.</param>
	/// <returns>Повний ключ кешу.</returns>
	public string ComposeKey(string key)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(key);

		return string.IsNullOrWhiteSpace(KeyPrefix)
			? key
			: $"{KeyPrefix.Trim()}:{key.Trim()}";
	}
}
