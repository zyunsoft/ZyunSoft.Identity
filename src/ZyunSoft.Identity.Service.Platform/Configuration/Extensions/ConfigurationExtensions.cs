using Microsoft.Extensions.Configuration;

namespace ZyunSoft.Identity.Service.Platform.Configuration.Extensions;

/// <summary>
/// Розширення для читання обов'язкових значень із configuration/environment.
/// </summary>
internal static class ConfigurationExtensions
{
	/// <summary>
	/// Отримує обов'язковий рядок.
	/// </summary>
	/// <param name="configuration">Конфігурація.</param>
	/// <param name="key">Ключ.</param>
	/// <returns>Значення.</returns>
	internal static string GetRequiredString(this IConfiguration configuration, string key)
	{
		ArgumentNullException.ThrowIfNull(configuration);
		ArgumentException.ThrowIfNullOrWhiteSpace(key);

		var value = configuration[key];
		if (string.IsNullOrWhiteSpace(value))
		{
			throw new InvalidOperationException(
				$"Змінна середовища '{key}' має бути заповнена.");
		}

		return value;
	}

	/// <summary>
	/// Отримує обов'язковий GUID.
	/// </summary>
	/// <param name="configuration">Конфігурація.</param>
	/// <param name="key">Ключ.</param>
	/// <returns>GUID.</returns>
	internal static Guid GetRequiredGuid(this IConfiguration configuration, string key)
	{
		ArgumentNullException.ThrowIfNull(configuration);
		ArgumentException.ThrowIfNullOrWhiteSpace(key);

		var value = configuration.GetRequiredString(key);
		if (!Guid.TryParse(value, out Guid result))
		{
			throw new InvalidOperationException(
				$"Змінна середовища '{key}' має містити коректний GUID.");
		}

		return result;
	}
}
