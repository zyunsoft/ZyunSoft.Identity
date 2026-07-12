using ZyunSoft.Identity.Service.SharedKernel.Exceptions;

namespace ZyunSoft.Identity.Service.SharedKernel.ValueObjects.Nickname.Exceptions;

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
