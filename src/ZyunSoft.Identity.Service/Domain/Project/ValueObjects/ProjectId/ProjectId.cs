using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.Id;

namespace ZyunSoft.Identity.Service.Domain.Project.ValueObjects.ProjectId;

/// <summary>
/// Внутрішній ідентифікатор проєкта.
/// </summary>
public sealed record ProjectId : IdValueObject
{
	/// <summary>
	/// Створює внутрішній ідентифікатор проєкта.
	/// </summary>
	/// <param name="value">Числове значення ідентифікатора проєкта.</param>
	public ProjectId(long value = 0) : base(value)
	{
	}
}
