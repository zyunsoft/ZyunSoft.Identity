using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.ExternalId.Exceptions;

namespace ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.ExternalId;

/// <summary>
/// Зовнішній UUID ідентифікатор.
/// </summary>
public record ExternalIdValueObject
{
	/// <summary>
	/// UUID значення зовнішнього ідентифікатора.
	/// </summary>
	public Guid Value { get; }

	/// <summary>
	/// Створює зовнішній UUID ідентифікатор.
	/// </summary>
	/// <param name="value">UUID значення зовнішнього ідентифікатора.</param>
	/// <exception cref="ExternalIdEmptyException">Виникає, коли UUID значення порожнє.</exception>
	public ExternalIdValueObject(Guid value)
	{
		if (value == Guid.Empty)
		{
			throw new ExternalIdEmptyException();
		}

		Value = value;
	}

	/// <summary>
	/// Повертає рядкове представлення UUID.
	/// </summary>
	/// <returns>Рядкове представлення UUID.</returns>
	public override string ToString()
	{
		return Value.ToString();
	}
}
