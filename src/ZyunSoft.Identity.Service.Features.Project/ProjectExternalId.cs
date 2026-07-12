using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.Uuid;

namespace ZyunSoft.Identity.Service.Features.Project;

/// <summary>
/// Зовнішній UUID ідентифікатор проєкта.
/// </summary>
public sealed record ProjectExternalId : Uuid
{
	/// <summary>
	/// Створює зовнішній UUID ідентифікатор проєкта.
	/// </summary>
	/// <param name="value">UUID значення зовнішнього ідентифікатора проєкта.</param>
	public ProjectExternalId(Guid value) : base(value)
	{
	}

	/// <summary>
	/// Створює новий зовнішній UUID ідентифікатор проєкта.
	/// </summary>
	/// <returns>Новий зовнішній UUID ідентифікатор проєкта.</returns>
	public static ProjectExternalId NewId()
	{
		return new ProjectExternalId(Guid.NewGuid());
	}
}
