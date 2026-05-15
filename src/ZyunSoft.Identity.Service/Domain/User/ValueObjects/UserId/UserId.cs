using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.Id;

namespace ZyunSoft.Identity.Service.Domain.User.ValueObjects.UserId;

/// <summary>
/// Ідентифікатор користувача.
/// </summary>
public sealed record UserId : IdValueObject
{
	/// <summary>
	/// Створює ідентифікатор користувача.
	/// </summary>
	/// <param name="value">Числове значення ідентифікатора користувача.</param>
	public UserId(long value = 0) : base(value)
	{
	}
}
