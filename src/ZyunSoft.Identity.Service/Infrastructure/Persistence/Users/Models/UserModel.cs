namespace ZyunSoft.Identity.Service.Infrastructure.Persistence.Users.Models;

/// <summary>
/// Модель користувача для persistence-рівня.
/// </summary>
internal sealed record UserModel : UserDataModel
{
	/// <summary>
	/// Внутрішній ідентифікатор користувача.
	/// </summary>
	public long Id { get; init; }
}
