using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.Fingerprint.Exceptions;

namespace ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.Fingerprint;

/// <summary>
/// Фінгерпрінт значення.
/// </summary>
public record FingerprintValueObject
{
	/// <summary>
	/// Нормалізоване значення фінгерпрінта.
	/// </summary>
	public string Value { get; }

	/// <summary>
	/// Створює фінгерпрінт з валідацією.
	/// </summary>
	/// <param name="value">Рядкове значення фінгерпрінта.</param>
	/// <exception cref="FingerprintEmptyException">Виникає, коли значення порожнє.</exception>
	public FingerprintValueObject(string value)
	{
		if (string.IsNullOrWhiteSpace(value))
		{
			throw new FingerprintEmptyException();
		}

		Value = value.Trim();
	}

	/// <summary>
	/// Повертає рядкове представлення фінгерпрінта.
	/// </summary>
	/// <returns>Рядкове представлення фінгерпрінта.</returns>
	public override string ToString()
	{
		return Value;
	}

	/// <summary>
	/// Перевіряє, чи збігається фінгерпрінт з іншим значенням.
	/// </summary>
	/// <param name="fingerprint">Рядкове значення фінгерпрінта для порівняння.</param>
	/// <returns>True, якщо значення збігаються.</returns>
	public bool Matches(string fingerprint)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(fingerprint);

		return string.Equals(Value, fingerprint, StringComparison.Ordinal);
	}
}
