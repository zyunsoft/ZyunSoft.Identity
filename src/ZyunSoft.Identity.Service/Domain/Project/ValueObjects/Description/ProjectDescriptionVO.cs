using ZyunSoft.Identity.Service.Domain.Project.ValueObjects.Description.Exceptions;

namespace ZyunSoft.Identity.Service.Domain.Project.ValueObjects.Description;

/// <summary>
/// Опис проєкта.
/// </summary>
public sealed record ProjectDescriptionVO
{
	private const int MaxLength = 500;

	/// <summary>
	/// Нормалізований опис проєкта.
	/// </summary>
	public string Value { get; }

	/// <summary>
	/// Створює опис проєкта з валідацією.
	/// </summary>
	/// <param name="value">Рядкове значення опису проєкта.</param>
	/// <exception cref="ProjectDescriptionTooLongException">Виникає, коли опис занадто довгий.</exception>
	public ProjectDescriptionVO(string? value = null)
	{
		value = value?.Trim() ?? string.Empty;

		if (value.Length > MaxLength)
		{
			throw new ProjectDescriptionTooLongException(MaxLength);
		}

		Value = value;
	}

	/// <summary>
	/// Чи є опис порожнім.
	/// </summary>
	public bool IsEmpty => Value.Length == 0;

	/// <summary>
	/// Повертає рядкове представлення опису проєкта.
	/// </summary>
	/// <returns>Рядкове представлення опису проєкта.</returns>
	public override string ToString()
	{
		return Value;
	}
}
