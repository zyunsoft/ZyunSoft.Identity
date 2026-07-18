using System.Globalization;

using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.Id.Exceptions;

namespace ZyunSoft.Identity.Service.SharedKernel.ValueObjects.Id;

/// <summary>
/// Внутрішній числовий ідентифікатор.
/// </summary>
public record Id
{
	/// <summary>
	/// Числове значення ідентифікатора.
	/// </summary>
	public long Value { get; }

	/// <summary>
	/// Визначає, чи ідентифікатор ще не був призначений сховищем.
	/// </summary>
	public bool IsNew => Value == 0;

	/// <summary>
	/// Створює внутрішній числовий ідентифікатор з числового значення.
	/// </summary>
	/// <param name="value">Числове значення ідентифікатора.</param>
	/// <exception cref="IdNegativeException">Виникає, коли числове значення від'ємне.</exception>
	public Id(long value)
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
