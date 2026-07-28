using ZyunSoft.Identity.Service.Features.User.Exceptions;
using ZyunSoft.Identity.Service.Features.User.ExternalAccount;
using ZyunSoft.Identity.Service.Features.User.Permissions;
using ZyunSoft.Identity.Service.Features.User.TwoFactorAuthentication.Exceptions;
using ZyunSoft.Identity.Service.SharedKernel.Enums;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.Nickname;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.ProviderIdentity;

namespace ZyunSoft.Identity.Service.Features.User;

/// <summary>
/// Агрегат користувача.
/// </summary>
public sealed class User
{
	/// <summary>
	/// Внутрішній ідентифікатор користувача.
	/// </summary>
	public UserId Id { get; }

	/// <summary>
	/// Вся змінна інформація користувача.
	/// </summary>
	public UserData Data { get; }

	internal User(UserId id, UserData data)
	{
		ArgumentNullException.ThrowIfNull(id);
		ArgumentNullException.ThrowIfNull(data);

		Id = id;
		Data = data;
	}

	/// <summary>
	/// Створює нового користувача.
	/// </summary>
	/// <param name="nickname">Нікнейм користувача.</param>
	/// <param name="permissions">Права користувача.</param>
	/// <returns>Новий агрегат користувача.</returns>
	public static User Create(Nickname nickname, UserPermissions permissions)
	{
		DateTimeOffset now = DateTimeOffset.UtcNow;
		return new User(new UserId(0), new UserData(UserExternalId.NewId(), nickname, permissions, now, now));
	}

	/// <summary>
	/// Видаляє зовнішній акаунт користувача.
	/// </summary>
	public bool UnlinkProvider(Provider provider, string providerId)
	{
		UserExternalAccount? externalAccount = Data.ExternalAccounts.FirstOrDefault(account => account.MatchesProvider(provider, providerId));
		if (externalAccount is null)
		{
			return false;
		}

		if (Data.ExternalAccounts.Count <= 1)
		{
			throw new UserLastProviderRemovalException();
		}

		var removed = Data.ExternalAccountsMutable.Remove(externalAccount);
		if (removed)
		{
			Data.Touch();
		}

		return removed;
	}

	/// <summary>Змінює ідентифікатор зовнішнього акаунта.</summary>
	/// <returns><see langword="true"/>, якщо спосіб входу знайдено та змінено.</returns>
	public bool ChangeProviderId(Provider provider, string providerId, string newProviderId)
	{
		UserExternalAccount? externalAccount = Data.ExternalAccounts.FirstOrDefault(account => account.MatchesProvider(provider, providerId));
		if (externalAccount is null)
		{
			return false;
		}

		ProviderIdentity newIdentity = new(provider, newProviderId);
		if (externalAccount.ProviderIdentity == newIdentity)
		{
			return false;
		}

		if (Data.ExternalAccounts.Any(account => account != externalAccount && account.MatchesProvider(provider, newIdentity.ProviderId)))
		{
			throw new UserProviderAlreadyLinkedException();
		}

		_ = Data.ExternalAccountsMutable.Remove(externalAccount);
		Data.ExternalAccountsMutable.Add(new UserExternalAccount(Id, newIdentity));
		Data.Touch();
		return true;
	}

	/// <summary>
	/// Вмикає двофакторну перевірку через TOTP.
	/// </summary>
	/// <param name="protectedTotpSecret">Захищений секрет TOTP.</param>
	public void EnableTotp(string protectedTotpSecret)
	{
		Data.EnableTotp(protectedTotpSecret);
	}

	/// <summary>
	/// Вимикає двофакторну перевірку через TOTP.
	/// </summary>
	public void DisableTotp()
	{
		Data.DisableTotp();
	}

	/// <summary>
	/// Повертає захищений секрет TOTP.
	/// </summary>
	/// <returns>Захищений секрет TOTP.</returns>
	/// <exception cref="TotpNotEnabledException">Виникає, коли TOTP не увімкнено.</exception>
	public string GetRequiredProtectedTotpSecret()
	{
		return Data.ProtectedTotpSecret ?? throw new TotpNotEnabledException();
	}
}
