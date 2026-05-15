using System.Globalization;

using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.Id.Exceptions;

namespace ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.Id;

/// <summary>
/// Внутрішній числовий ідентифікатор.
/// </summary>
public record IdValueObject
{
	/// <summary>
	/// Числове значення ідентифікатора.
	/// </summary>
	public long Value { get; }

	/// <summary>
	/// Створює внутрішній числовий ідентифікатор з числового значення.
	/// </summary>
	/// <param name="value">Числове значення ідентифікатора.</param>
	/// <exception cref="IdNegativeException">Виникає, коли числове значення від'ємне.</exception>
	public IdValueObject(long value)
	{
		if (value < 0)
		{
			throw new IdNegativeException();
		}

		Value = value;
	}

	/// <summary>
	/// Повертає рядкове представлення ідентифікатора.
	/// </summary>
	/// <returns>Рядкове представлення ідентифікатора.</returns>
	public override string ToString()
	{
		return Value.ToString(CultureInfo.InvariantCulture);
	}
}
