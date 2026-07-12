using ZyunSoft.Identity.Service.SharedKernel.Exceptions;

namespace ZyunSoft.Identity.Service.Features.Project.Name.Exceptions;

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
