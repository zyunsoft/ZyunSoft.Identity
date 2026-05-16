using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.ExternalId;

namespace ZyunSoft.Identity.Service.Domain.User.ValueObjects.ExternalId;

/// <summary>
/// Зовнішній UUID ідентифікатор користувача.
/// </summary>
public record UserExternalIdVO : ExternalIdVO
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
