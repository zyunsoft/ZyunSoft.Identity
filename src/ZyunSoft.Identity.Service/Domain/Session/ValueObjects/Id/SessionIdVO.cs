using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.ExternalId;

namespace ZyunSoft.Identity.Service.Domain.Session.ValueObjects.Id;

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
