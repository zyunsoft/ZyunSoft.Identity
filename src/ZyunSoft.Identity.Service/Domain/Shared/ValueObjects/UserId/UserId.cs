namespace ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.UserId;

/// <summary>
/// Ідентифікатор користувача.
/// </summary>
public sealed record UserId : Id.Id
{
	/// <summary>
	/// Створює ідентифікатор користувача.
	/// </summary>
	/// <param name="value">Числове значення ідентифікатора користувача.</param>
	public UserId(long value) : base(value)
	{
	}
}
