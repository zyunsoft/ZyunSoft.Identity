using System.Text.RegularExpressions;

using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.Nickname.Exceptions;

namespace ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.Nickname;

/// <summary>
/// Значення для нікнейма користувача.
/// </summary>
public sealed partial record NicknameValueObject
{
	private const int MinLength = 3;
	private const int MaxLength = 20;

	private static readonly Regex AllowedRegex = NicknameRegex();

	/// <summary>
	/// Значення нікнейма користувача.
	/// </summary>
	public string Value { get; }

	/// <summary>
	/// Створює новий нікнейм користувача з валідацією.
	/// </summary>
	public NicknameValueObject(string value)
	{
		if (string.IsNullOrWhiteSpace(value))
		{
			throw new NicknameEmptyException();
		}

		value = value.Trim().ToLowerInvariant();

		if (value.Length < MinLength)
		{
			throw new NicknameTooShortException(MinLength);
		}

		if (value.Length > MaxLength)
		{
			throw new NicknameTooLongException(MaxLength);
		}

		if (!AllowedRegex.IsMatch(value))
		{
			throw new NicknameInvalidCharactersException();
		}

		Value = value;
	}

	/// <summary>
	/// Повертає рядкове представлення нікнейма.
	/// </summary>
	/// <returns>Рядкове представлення нікнейма.</returns>
	public override string ToString()
	{
		return Value;
	}

	[GeneratedRegex(@"^[a-z0-9_]+$", RegexOptions.CultureInvariant)]
	private static partial Regex NicknameRegex();
}
