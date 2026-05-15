using ZyunSoft.Identity.Service.Domain.Project.ValueObjects.RequiredProviders.Exceptions;
using ZyunSoft.Identity.Service.Domain.Shared.Enums;

namespace ZyunSoft.Identity.Service.Domain.Project.ValueObjects.RequiredProviders;

/// <summary>
/// Обов'язкові провайдери для проєкта.
/// </summary>
public sealed record RequiredProviders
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
	/// <exception cref="RequiredProvidersInvalidException">Виникає, коли маска містить невідомі біти.</exception>
	public RequiredProviders(Provider value = Provider.None)
	{
		if ((value & ~KnownProviders) != Provider.None)
		{
			throw new RequiredProvidersInvalidException();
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
		return (Value & provider) == provider;
	}

	/// <summary>
	/// Додає провайдер до обов'язкових.
	/// </summary>
	/// <param name="provider">Провайдер для додавання.</param>
	/// <returns>Новий набір обов'язкових провайдерів.</returns>
	public RequiredProviders Add(Provider provider)
	{
		return new(Value | provider);
	}

	/// <summary>
	/// Прибирає провайдер з обов'язкових.
	/// </summary>
	/// <param name="provider">Провайдер для видалення.</param>
	/// <returns>Новий набір обов'язкових провайдерів.</returns>
	public RequiredProviders Remove(Provider provider)
	{
		return new(Value & ~provider);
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
