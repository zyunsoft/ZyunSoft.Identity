using ZyunSoft.Identity.Service.Domain.Shared.Enums;
using ZyunSoft.Identity.Service.Domain.Shared.Helpers;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.ProviderIdentity.Exceptions;

namespace ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.ProviderIdentity;

/// <summary>
/// Ідентичність зовнішнього акаунта.
/// </summary>
public sealed record ProviderIdentityVO
{
	/// <summary>
	/// Провайдер.
	/// </summary>
	public Provider Provider { get; }

	/// <summary>
	/// Ідентифікатор користувача у провайдера.
	/// </summary>
	public string ProviderId { get; }

	/// <summary>
	/// Створює provider identity.
	/// </summary>
	/// <param name="provider">Провайдер.</param>
	/// <param name="providerId">Ідентифікатор у провайдера.</param>
	public ProviderIdentityVO(Provider provider, string providerId)
	{
		if (!FlagsHelper.IsSingleFlag(provider))
		{
			throw new ProviderIdentityInvalidException();
		}

		if (string.IsNullOrWhiteSpace(providerId))
		{
			throw new ProviderIdentityProviderIdEmptyException();
		}

		Provider = provider;
		ProviderId = providerId.Trim();
	}

	/// <summary>
	/// Перевіряє збіг provider identity.
	/// </summary>
	public bool MatchesProvider(Provider provider, string providerId)
	{
		return Provider == provider && string.Equals(ProviderId, providerId.Trim(), StringComparison.Ordinal);
	}

	/// <summary>
	/// Повертає текстове представлення provider identity.
	/// </summary>
	public override string ToString()
	{
		return $"{Provider}:{ProviderId}";
	}
}
