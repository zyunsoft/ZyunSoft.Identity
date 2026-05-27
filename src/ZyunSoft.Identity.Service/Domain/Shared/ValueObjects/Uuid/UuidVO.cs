using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.Uuid.Exceptions;

namespace ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.Uuid;

/// <summary>
/// UUID ідентифікатор.
/// </summary>
public record UuidVO
{
	/// <summary>
	/// UUID значення.
	/// </summary>
	public Guid Value { get; }

	/// <summary>
	/// Створює UUID ідентифікатор.
	/// </summary>
	/// <param name="value">UUID значення.</param>
	/// <exception cref="UuidEmptyException">Виникає, коли UUID значення порожнє.</exception>
	public UuidVO(Guid value)
	{
		if (value == Guid.Empty)
		{
			throw new UuidEmptyException();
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
