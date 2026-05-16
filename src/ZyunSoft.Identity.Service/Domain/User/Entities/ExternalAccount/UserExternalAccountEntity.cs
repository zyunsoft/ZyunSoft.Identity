using ZyunSoft.Identity.Service.Domain.Shared.Enums;
using ZyunSoft.Identity.Service.Domain.User.Entities.ExternalAccount.ValueObjects.Identity;
using ZyunSoft.Identity.Service.Domain.User.ValueObjects.Id;

namespace ZyunSoft.Identity.Service.Domain.User.Entities.ExternalAccount;

/// <summary>
/// Зовнішній акаунт користувача.
/// </summary>
public sealed class UserExternalAccountEntity
{
	/// <summary>
	/// Ідентифікатор користувача.
	/// </summary>
	public UserIdVO UserId { get; }

	/// <summary>
	/// Значення зовнішнього акаунта.
	/// </summary>
	public UserExternalAccountIdentityVO Account { get; }

	internal UserExternalAccountEntity(UserIdVO userId, UserExternalAccountIdentityVO account)
	{
		ArgumentNullException.ThrowIfNull(userId);
		ArgumentNullException.ThrowIfNull(account);

		UserId = userId;
		Account = account;
	}

	/// <summary>
	/// Перевіряє, чи збігається провайдер та його ідентифікатор.
	/// </summary>
	/// <param name="provider">Провайдер зовнішнього акаунта.</param>
	/// <param name="providerId">Ідентифікатор користувача у провайдера.</param>
	/// <returns>True, якщо провайдер збігається.</returns>
	public bool MatchesProvider(Provider provider, string providerId)
	{
		return Account.MatchesProvider(provider, providerId);
	}
}
