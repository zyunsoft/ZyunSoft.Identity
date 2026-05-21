namespace ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.ExternalId;

/// <summary>
/// Ідентифікатор сесії.
/// </summary>
public sealed record SessionIdVO : ExternalIdVO
{
	/// <summary>
	/// Створює ідентифікатор сесії.
	/// </summary>
	/// <param name="value">UUID значення ідентифікатора сесії.</param>
	public SessionIdVO(Guid value) : base(value)
	{
	}

	/// <summary>
	/// Створює новий ідентифікатор сесії.
	/// </summary>
	/// <returns>Новий ідентифікатор сесії.</returns>
	public static SessionIdVO NewId()
	{
		return new SessionIdVO(Guid.NewGuid());
	}
}
