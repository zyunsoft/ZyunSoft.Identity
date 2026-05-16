using ZyunSoft.Identity.Service.Domain.Shared.Exceptions;

namespace ZyunSoft.Identity.Service.Domain.Project.ValueObjects.Name.Exceptions;

/// <summary>
/// Назва проєкта перевищує максимально допустиму довжину.
/// </summary>
public sealed class ProjectNameTooLongException(int maxLength) : DomainException
{
	/// <summary>
	/// Максимально допустима довжина назви проєкта.
	/// </summary>
	public int MaxLength { get; } = maxLength;
}
