using ZyunSoft.Identity.Service.Domain.Shared.Exceptions;

namespace ZyunSoft.Identity.Service.Domain.Project.ValueObjects.Description.Exceptions;

/// <summary>
/// Опис проєкта перевищує максимально допустиму довжину.
/// </summary>
public sealed class ProjectDescriptionTooLongException(int maxLength) : DomainException
{
	/// <summary>
	/// Максимально допустима довжина опису проєкта.
	/// </summary>
	public int MaxLength { get; } = maxLength;
}
