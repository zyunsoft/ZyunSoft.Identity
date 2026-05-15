using ZyunSoft.Identity.Service.Domain.Shared.Exceptions;

namespace ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.Nickname.Exceptions;

/// <summary>
/// Нікнейм користувача менший за мінімально допустиму довжину.
/// </summary>
public sealed class NicknameTooShortException(int minLength) : DomainException
{
	/// <summary>
	/// Мінімальна допустима довжина нікнейма.
	/// </summary>
	public int MinLength { get; } = minLength;
}
