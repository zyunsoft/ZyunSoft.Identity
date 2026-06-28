using ZyunSoft.Identity.Service.Domain.Project.ValueObjects.RequiredProviders.Exceptions;
using ZyunSoft.Identity.Service.Domain.Shared.Enums;
using ZyunSoft.Identity.Service.Domain.Shared.Helpers;

namespace ZyunSoft.Identity.Service.Domain.Project.ValueObjects.RequiredProviders;

/// <summary>
/// Обов'язкові провайдери для проєкта.
/// </summary>
public sealed record ProjectRequiredProviders
{
	private const Provider KnownProviders = Provider.Discord | Provider.Telegram | Provider.Google;

	/// <summary>
	/// Значення обов'язкових провайдерів.
	/// </summary>
	public Provider Value { get; }

	/// <summary>
	/// Створює набір обов'язкових провайдерів.
	/// </summary>
	/// <param name="value">Бітова маска провайдерів.</param>
	/// <exception cref="ProjectRequiredProvidersInvalidException">Виникає, коли маска містить невідомі біти.</exception>
	public ProjectRequiredProviders(Provider value = Provider.None)
	{
		if (!FlagsHelper.HasOnlyKnownBits(value, KnownProviders))
		{
			throw new ProjectRequiredProvidersInvalidException();
		}

		Value = value;
	}

	/// <summary>
	/// Перевіряє, чи є провайдер обов'язковим.
	/// </summary>
	/// <param name="provider">Провайдер для перевірки.</param>
	/// <returns>True, якщо провайдер обов'язковий.</returns>
	public bool Contains(Provider provider)
	{
		return FlagsHelper.Contains(Value, provider);
	}

	/// <summary>
	/// Перевіряє, чи бракує хоча б одного обов'язкового провайдера.
	/// </summary>
	/// <param name="connectedProviders">Підключені провайдери.</param>
	/// <returns>True, якщо бракує хоча б одного провайдера.</returns>
	public bool HasAnyMissing(Provider connectedProviders)
	{
		return FlagsHelper.HasAnyMissing(Value, connectedProviders);
	}

	/// <summary>
	/// Додає провайдер до обов'язкових.
	/// </summary>
	/// <param name="provider">Провайдер для додавання.</param>
	/// <returns>Новий набір обов'язкових провайдерів.</returns>
	public ProjectRequiredProviders Add(Provider provider)
	{
		return new(FlagsHelper.Add(Value, provider));
	}

	/// <summary>
	/// Прибирає провайдер з обов'язкових.
	/// </summary>
	/// <param name="provider">Провайдер для видалення.</param>
	/// <returns>Новий набір обов'язкових провайдерів.</returns>
	public ProjectRequiredProviders Remove(Provider provider)
	{
		return new(FlagsHelper.Remove(Value, provider));
	}

	/// <summary>
	/// Повертає рядкове представлення бітової маски провайдерів.
	/// </summary>
	/// <returns>Рядкове представлення провайдерів.</returns>
	public override string ToString()
	{
		return Value.ToString();
	}
}
