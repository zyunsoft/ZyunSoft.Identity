using ZyunSoft.Identity.Service.Infrastructure.Persistence.Users.Stores.ExternalAccount;

namespace ZyunSoft.Identity.Service.Infrastructure.Persistence.Users.Models;

/// <summary>
/// Модель користувача з даними для persistence-рівня.
/// </summary>
internal record UserDataModel
{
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
