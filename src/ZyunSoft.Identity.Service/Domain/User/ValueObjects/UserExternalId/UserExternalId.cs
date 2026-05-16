using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.ExternalId;

namespace ZyunSoft.Identity.Service.Domain.User.ValueObjects.UserExternalId;

/// <summary>
/// Зовнішній UUID ідентифікатор користувача.
/// </summary>
public record UserExternalId : ExternalIdValueObject
{
	/// <summary>
	/// Створює новий зовнішній UUID ідентифікатор користувача.
	/// </summary>
	/// <param name="value">UUID значення зовнішнього ідентифікатора.</param>
	public UserExternalId(Guid value) : base(value)
	{
	}

	/// <summary>
	/// Створює новий зовнішній UUID ідентифікатор користувача.
	/// </summary>
	/// <returns>Новий зовнішній UUID ідентифікатор користувача.</returns>
	public static UserExternalId NewId()
	{
		return new UserExternalId(Guid.NewGuid());
	}
}
