using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.Uuid;

namespace ZyunSoft.Identity.Service.Features.User;

/// <summary>
/// Зовнішній UUID ідентифікатор користувача.
/// </summary>
public record UserExternalId : Uuid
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
