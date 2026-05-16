using System.Globalization;

namespace ZyunSoft.Identity.Service.Domain.Shared.Helpers;

/// <summary>
/// Хелпер для flags-типів.
/// </summary>
internal static class FlagsHelper
{
	/// <summary>
	/// Перевіряє, чи значення містить рівно один прапорець.
	/// </summary>
	/// <typeparam name="TEnum">Тип enum.</typeparam>
	/// <param name="value">Перевірюване значення.</param>
	/// <returns>True, якщо встановлено рівно один біт.</returns>
	internal static bool IsSingleFlag<TEnum>(TEnum value)
		where TEnum : struct, Enum
	{
		var rawValue = Convert.ToInt64(value, CultureInfo.InvariantCulture);
		return rawValue > 0 && (rawValue & (rawValue - 1)) == 0;
	}

	/// <summary>
	/// Перевіряє, чи значення містить тільки відомі біти.
	/// </summary>
	/// <typeparam name="TEnum">Тип enum.</typeparam>
	/// <param name="value">Перевірюване значення.</param>
	/// <param name="knownMask">Маска відомих значень.</param>
	/// <returns>True, якщо невідомих бітів немає.</returns>
	internal static bool HasOnlyKnownBits<TEnum>(TEnum value, TEnum knownMask)
		where TEnum : struct, Enum
	{
		var rawValue = Convert.ToInt64(value, CultureInfo.InvariantCulture);
		var rawMask = Convert.ToInt64(knownMask, CultureInfo.InvariantCulture);
		return (rawValue & ~rawMask) == 0;
	}

	/// <summary>
	/// Перевіряє, чи значення містить прапорець.
	/// </summary>
	/// <typeparam name="TEnum">Тип enum.</typeparam>
	/// <param name="value">Поточне значення.</param>
	/// <param name="flag">Прапорець для перевірки.</param>
	/// <returns>True, якщо прапорець встановлено.</returns>
	internal static bool Contains<TEnum>(TEnum value, TEnum flag)
		where TEnum : struct, Enum
	{
		var rawValue = Convert.ToInt64(value, CultureInfo.InvariantCulture);
		var rawFlag = Convert.ToInt64(flag, CultureInfo.InvariantCulture);
		return (rawValue & rawFlag) == rawFlag;
	}

	/// <summary>
	/// Додає прапорець до поточного значення.
	/// </summary>
	/// <typeparam name="TEnum">Тип enum.</typeparam>
	/// <param name="value">Поточне значення.</param>
	/// <param name="flag">Прапорець для додавання.</param>
	/// <returns>Нове значення enum.</returns>
	internal static TEnum Add<TEnum>(TEnum value, TEnum flag)
		where TEnum : struct, Enum
	{
		var rawValue = Convert.ToInt64(value, CultureInfo.InvariantCulture);
		var rawFlag = Convert.ToInt64(flag, CultureInfo.InvariantCulture);
		return (TEnum)Enum.ToObject(typeof(TEnum), rawValue | rawFlag);
	}

	/// <summary>
	/// Прибирає прапорець з поточного значення.
	/// </summary>
	/// <typeparam name="TEnum">Тип enum.</typeparam>
	/// <param name="value">Поточне значення.</param>
	/// <param name="flag">Прапорець для видалення.</param>
	/// <returns>Нове значення enum.</returns>
	internal static TEnum Remove<TEnum>(TEnum value, TEnum flag)
		where TEnum : struct, Enum
	{
		var rawValue = Convert.ToInt64(value, CultureInfo.InvariantCulture);
		var rawFlag = Convert.ToInt64(flag, CultureInfo.InvariantCulture);
		return (TEnum)Enum.ToObject(typeof(TEnum), rawValue & ~rawFlag);
	}
}
