using ZyunSoft.Identity.Service.Domain.Shared.Enums;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.ProviderIdentity;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.UserId;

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
	public ProviderIdentityVO ProviderIdentity { get; }

	internal UserExternalAccountEntity(UserIdVO userId, ProviderIdentityVO providerIdentity)
	{
		ArgumentNullException.ThrowIfNull(userId);
		ArgumentNullException.ThrowIfNull(providerIdentity);

		UserId = userId;
		ProviderIdentity = providerIdentity;
	}

	/// <summary>
	/// Перевіряє, чи збігається провайдер та його ідентифікатор.
	/// </summary>
	/// <param name="provider">Провайдер зовнішнього акаунта.</param>
	/// <param name="providerId">Ідентифікатор користувача у провайдера.</param>
	/// <returns>True, якщо провайдер збігається.</returns>
	public bool MatchesProvider(Provider provider, string providerId)
	{
		return ProviderIdentity.MatchesProvider(provider, providerId);
	}
}
