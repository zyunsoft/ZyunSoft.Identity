using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.ExternalId;

namespace ZyunSoft.Identity.Service.Domain.Project.ValueObjects.ExternalId;

/// <summary>
/// Зовнішній UUID ідентифікатор проєкта.
/// </summary>
public sealed record ProjectExternalIdVO : ExternalIdVO
{
	/// <summary>
	/// Створює зовнішній UUID ідентифікатор проєкта.
	/// </summary>
	/// <param name="value">UUID значення зовнішнього ідентифікатора проєкта.</param>
	public ProjectExternalIdVO(Guid value) : base(value)
	{
	}

	/// <summary>
	/// Створює новий зовнішній UUID ідентифікатор проєкта.
	/// </summary>
	/// <returns>Новий зовнішній UUID ідентифікатор проєкта.</returns>
	public static ProjectExternalIdVO NewId()
	{
		return new ProjectExternalIdVO(Guid.NewGuid());
	}
}
