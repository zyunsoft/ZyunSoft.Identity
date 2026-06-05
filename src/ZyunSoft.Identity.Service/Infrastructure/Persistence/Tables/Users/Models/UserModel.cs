namespace ZyunSoft.Identity.Service.Infrastructure.Persistence.Tables.Users.Models;

/// <summary>
/// Модель користувача для persistence-рівня.
/// </summary>
internal sealed record UserModel
{
	/// <summary>
	/// Внутрішній ідентифікатор користувача.
	/// </summary>
	public long Id { get; init; }

	/// <summary>
	/// Зовнішній UUID ідентифікатор користувача.
	/// </summary>
	public Guid ExternalId { get; init; }

	/// <summary>
	/// Нікнейм користувача.
	/// </summary>
	public string Nickname { get; init; } = string.Empty;

	/// <summary>
	/// Права користувача.
	/// </summary>
	public long Permissions { get; init; }

	/// <summary>
	/// Зовнішні акаунти користувача.
	/// </summary>
	public IReadOnlyCollection<UserExternalAccountModel> ExternalAccounts { get; init; } = [];
}
