using ZyunSoft.Identity.Service.Domain.Shared.Exceptions;

namespace ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.Nickname.Exceptions;

/// <summary>
/// Нікнейм користувача перевищує максимально допустиму довжину.
/// </summary>
public sealed class NicknameTooLongException(int maxLength) : DomainException
{
	/// <summary>
	/// Максимальна допустима довжина нікнейма.
	/// </summary>
	public int MaxLength { get; } = maxLength;
}
