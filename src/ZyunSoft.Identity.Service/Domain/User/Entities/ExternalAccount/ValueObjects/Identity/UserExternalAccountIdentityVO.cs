using ZyunSoft.Identity.Service.Domain.Shared.Enums;
using ZyunSoft.Identity.Service.Domain.Shared.Helpers;
using ZyunSoft.Identity.Service.Domain.User.Entities.ExternalAccount.ValueObjects.Identity.Exceptions;

namespace ZyunSoft.Identity.Service.Domain.User.Entities.ExternalAccount.ValueObjects.Identity;

/// <summary>
/// Зовнішній акаунт користувача.
/// </summary>
public sealed record UserExternalAccountIdentityVO
{
	/// <summary>
	/// Провайдер зовнішнього акаунта.
	/// </summary>
	public Provider Provider { get; }

	/// <summary>
	/// Ідентифікатор користувача у провайдера.
	/// </summary>
	public string ProviderId { get; }

	/// <summary>
	/// Створює зовнішній акаунт користувача.
	/// </summary>
	/// <param name="provider">Провайдер зовнішнього акаунта.</param>
	/// <param name="providerId">Ідентифікатор користувача у провайдера.</param>
	/// <exception cref="UserExternalAccountInvalidProviderException">Виникає, коли провайдер некоректний.</exception>
	/// <exception cref="UserExternalAccountProviderIdEmptyException">Виникає, коли ідентифікатор порожній.</exception>
	public UserExternalAccountIdentityVO(Provider provider, string providerId)
	{
		if (!FlagsHelper.IsSingleFlag(provider))
		{
			throw new UserExternalAccountInvalidProviderException();
		}

		if (string.IsNullOrWhiteSpace(providerId))
		{
			throw new UserExternalAccountProviderIdEmptyException();
		}

		Provider = provider;
		ProviderId = NormalizeProviderId(providerId);
	}

	/// <summary>
	/// Перевіряє, чи збігається провайдер та його ідентифікатор.
	/// </summary>
	/// <param name="provider">Провайдер зовнішнього акаунта.</param>
	/// <param name="providerId">Ідентифікатор користувача у провайдера.</param>
	/// <returns>True, якщо провайдер збігається.</returns>
	public bool MatchesProvider(Provider provider, string providerId)
	{
		return Provider == provider && string.Equals(ProviderId, NormalizeProviderId(providerId), StringComparison.Ordinal);
	}

	/// <summary>
	/// Повертає рядкове представлення зовнішнього акаунта.
	/// </summary>
	/// <returns>Рядкове представлення.</returns>
	public override string ToString()
	{
		return $"{Provider}:{ProviderId}";
	}

	private static string NormalizeProviderId(string providerId)
	{
		return providerId.Trim();
	}
}
