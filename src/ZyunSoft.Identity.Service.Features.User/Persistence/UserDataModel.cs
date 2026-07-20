using ZyunSoft.Identity.Service.Features.User.ExternalAccount.Persistence;

namespace ZyunSoft.Identity.Service.Features.User.Persistence;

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
	/// Захищений секрет TOTP або null, якщо двофакторну перевірку вимкнено.
	/// </summary>
	public string? TotpSecret { get; init; }

	/// <summary>
	/// Час створення користувача.
	/// </summary>
	public DateTimeOffset CreatedAt { get; init; }

	/// <summary>
	/// Час останнього оновлення користувача.
	/// </summary>
	public DateTimeOffset UpdatedAt { get; init; }

	/// <summary>
	/// Зовнішні акаунти користувача.
	/// </summary>
	public IReadOnlyCollection<UserExternalAccountModel> ExternalAccounts { get; init; } = [];
}
