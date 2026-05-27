using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.Uuid;

namespace ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.SessionId;

/// <summary>
/// Ідентифікатор сесії.
/// </summary>
public sealed record SessionIdVO : UuidVO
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
