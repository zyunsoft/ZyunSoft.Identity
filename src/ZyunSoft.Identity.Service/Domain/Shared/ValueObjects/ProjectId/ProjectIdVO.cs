using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.Id;

namespace ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.ProjectId;

/// <summary>
/// Внутрішній ідентифікатор проєкта.
/// </summary>
public sealed record ProjectIdVO : IdVO
{
	/// <summary>
	/// Створює внутрішній ідентифікатор проєкта.
	/// </summary>
	/// <param name="value">Числове значення ідентифікатора проєкта.</param>
	public ProjectIdVO(long value = 0) : base(value)
	{
	}
}
