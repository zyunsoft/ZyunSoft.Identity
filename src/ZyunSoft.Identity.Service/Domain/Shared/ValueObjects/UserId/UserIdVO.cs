using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.Id;

namespace ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.UserId;

/// <summary>
/// Ідентифікатор користувача.
/// </summary>
public sealed record UserIdVO : IdVO
{
	/// <summary>
	/// Створює ідентифікатор користувача.
	/// </summary>
	/// <param name="value">Числове значення ідентифікатора користувача.</param>
	public UserIdVO(long value = 0) : base(value)
	{
	}
}
