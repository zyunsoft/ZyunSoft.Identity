using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.Uuid;

namespace ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.UserExternalId;

/// <summary>
/// Зовнішній UUID ідентифікатор користувача.
/// </summary>
public record UserExternalIdVO : UuidVO
{
	/// <summary>
	/// Створює новий зовнішній UUID ідентифікатор користувача.
	/// </summary>
	/// <param name="value">UUID значення зовнішнього ідентифікатора.</param>
	public UserExternalIdVO(Guid value) : base(value)
	{
	}

	/// <summary>
	/// Створює новий зовнішній UUID ідентифікатор користувача.
	/// </summary>
	/// <returns>Новий зовнішній UUID ідентифікатор користувача.</returns>
	public static UserExternalIdVO NewId()
	{
		return new UserExternalIdVO(Guid.NewGuid());
	}
}
