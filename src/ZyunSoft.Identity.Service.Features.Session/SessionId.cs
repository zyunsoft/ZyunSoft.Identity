using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.Uuid;

namespace ZyunSoft.Identity.Service.Features.Session;

/// <summary>
/// Ідентифікатор сесії.
/// </summary>
public sealed record SessionId : Uuid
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
