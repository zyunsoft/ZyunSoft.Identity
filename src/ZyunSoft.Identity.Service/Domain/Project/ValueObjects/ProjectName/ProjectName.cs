using ZyunSoft.Identity.Service.Domain.Project.ValueObjects.ProjectName.Exceptions;

namespace ZyunSoft.Identity.Service.Domain.Project.ValueObjects.ProjectName;

/// <summary>
/// Назва проєкта.
/// </summary>
public sealed record ProjectName
{
	private const int MaxLength = 120;

	/// <summary>
	/// Нормалізована назва проєкта.
	/// </summary>
	public string Value { get; }

	/// <summary>
	/// Створює назву проєкта з валідацією.
	/// </summary>
	/// <param name="value">Рядкове значення назви проєкта.</param>
	/// <exception cref="ProjectNameEmptyException">Виникає, коли назва порожня.</exception>
	/// <exception cref="ProjectNameTooLongException">Виникає, коли назва занадто довга.</exception>
	public ProjectName(string value)
	{
		if (string.IsNullOrWhiteSpace(value))
		{
			throw new ProjectNameEmptyException();
		}

		value = value.Trim();

		if (value.Length > MaxLength)
		{
			throw new ProjectNameTooLongException(MaxLength);
		}

		Value = value;
	}

	/// <summary>
	/// Повертає рядкове представлення назви проєкта.
	/// </summary>
	/// <returns>Рядкове представлення назви проєкта.</returns>
	public override string ToString()
	{
		return Value;
	}
}
