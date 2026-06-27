namespace ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.SessionId;

/// <summary>
/// Ідентифікатор сесії.
/// </summary>
public sealed record SessionId : Uuid.Uuid
{
	/// <summary>
	/// Створює ідентифікатор сесії.
	/// </summary>
	/// <param name="value">UUID значення ідентифікатора сесії.</param>
	public SessionId(Guid value) : base(value)
	{
	}

	/// <summary>
	/// Створює новий ідентифікатор сесії.
	/// </summary>
	/// <returns>Новий ідентифікатор сесії.</returns>
	public static SessionId NewId()
	{
		return new SessionId(Guid.NewGuid());
	}
}
