namespace ZyunSoft.Identity.Service.Infrastructure.Persistence.Users.Stores.ExternalAccount;

/// <summary>
/// Модель зовнішнього акаунта користувача для persistence-рівня.
/// </summary>
internal sealed record UserExternalAccountModel
{
	/// <summary>
	/// Ідентифікатор користувача.
	/// </summary>
	public long UserId { get; init; }

	/// <summary>
	/// Провайдер зовнішнього акаунта.
	/// </summary>
	public long Provider { get; init; }

	/// <summary>
	/// Ідентифікатор користувача у провайдерa.
	/// </summary>
	public string ProviderId { get; init; } = string.Empty;
}
