namespace ZyunSoft.Identity.Service.Features.User.Persistence;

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
