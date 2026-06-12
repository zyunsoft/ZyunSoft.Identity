using System.Globalization;

namespace ZyunSoft.Identity.Migrator.Environment;

internal static class MigrationEnvironment
{
	internal static long GetLong(string name)
	{
		return long.TryParse(GetRequiredString(name), NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)
			? value
			: throw new InvalidOperationException($"Значення змінної середовища '{name}' не є числом.");
	}

	internal static Guid GetGuid(string name)
	{
		return Guid.TryParse(GetRequiredString(name), out Guid value)
			? value
			: throw new InvalidOperationException($"Значення змінної середовища '{name}' не є GUID.");
	}

	internal static string GetString(string name)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(name);

		return GetRequiredString(name);
	}

	internal static string? GetOptionalString(string name)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(name);

		var value = System.Environment.GetEnvironmentVariable(name);
		return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
	}

	private static string GetRequiredString(string name)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(name);

		var value = System.Environment.GetEnvironmentVariable(name);
		if (string.IsNullOrWhiteSpace(value))
		{
			throw new InvalidOperationException($"Змінну середовища '{name}' не знайдено.");
		}

		return value.Trim();
	}
}
