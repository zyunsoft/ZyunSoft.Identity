namespace ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.ProjectId;

/// <summary>
/// Внутрішній ідентифікатор проєкта.
/// </summary>
public sealed record ProjectId : Id.Id
{
	/// <summary>
	/// Створює внутрішній ідентифікатор проєкта.
	/// </summary>
	/// <param name="value">Числове значення ідентифікатора проєкта.</param>
	public ProjectId(long value) : base(value)
	{
	}
}
