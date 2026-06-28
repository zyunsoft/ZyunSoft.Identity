using ZyunSoft.Identity.Service.Domain.Shared.Enums;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.Nickname;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.ProviderIdentity;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.UserExternalId;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.UserId;
using ZyunSoft.Identity.Service.Domain.User.Entities.ExternalAccount;
using ZyunSoft.Identity.Service.Domain.User.ValueObjects.Permissions;

namespace ZyunSoft.Identity.Service.Domain.User;

/// <summary>
/// Доменні дані користувача.
/// </summary>
public sealed class UserData
{
	/// <summary>
	/// Зовнішній UUID ідентифікатор користувача.
	/// </summary>
	public UserExternalId ExternalId { get; }

	/// <summary>
	/// Нікнейм користувача.
	/// </summary>
	public Nickname Nickname { get; internal set; }

	/// <summary>
	/// Права користувача.
	/// </summary>
	public UserPermissions Permissions { get; internal set; }

	/// <summary>
	/// Зовнішні акаунти користувача.
	/// </summary>
	public IReadOnlyCollection<UserExternalAccount> ExternalAccounts => ExternalAccountsMutable;
	internal List<UserExternalAccount> ExternalAccountsMutable { get; } = [];

	internal UserData(
		UserExternalId externalId,
		Nickname nickname,
		UserPermissions permissions,
		IEnumerable<UserExternalAccount>? externalAccounts = null)
	{
		ArgumentNullException.ThrowIfNull(externalId);
		ArgumentNullException.ThrowIfNull(nickname);
		ArgumentNullException.ThrowIfNull(permissions);

		ExternalId = externalId;
		Nickname = nickname;
		Permissions = permissions;

		if (externalAccounts is not null)
		{
			foreach (UserExternalAccount externalAccount in externalAccounts)
			{
				ArgumentNullException.ThrowIfNull(externalAccount);
				ExternalAccountsMutable.Add(externalAccount);
			}
		}
	}

	/// <summary>
	/// Змінює нікнейм користувача.
	/// </summary>
	public void ChangeNickname(Nickname nickname)
	{
		ArgumentNullException.ThrowIfNull(nickname);
		Nickname = nickname;
	}

	/// <summary>
	/// Оновлює права користувача.
	/// </summary>
	public void UpdatePermissions(UserPermissions permissions)
	{
		ArgumentNullException.ThrowIfNull(permissions);
		Permissions = permissions;
	}

	/// <summary>
	/// Перевіряє, чи є в користувача хоча б один акаунт цього провайдера.
	/// </summary>
	public bool HasProvider(Provider provider)
	{
		return ExternalAccounts.Any(account => account.ProviderIdentity.Provider == provider);
	}

	/// <summary>
	/// Додає зовнішній акаунт користувача.
	/// </summary>
	public void LinkProvider(UserId userId, Provider provider, string providerId)
	{
		ArgumentNullException.ThrowIfNull(userId);

		ProviderIdentity providerIdentity = new(provider, providerId);
		UserExternalAccount externalAccount = new(userId, providerIdentity);

		if (ExternalAccounts.Any(existing => existing.MatchesProvider(provider, providerId)))
		{
			return;
		}

		ExternalAccountsMutable.Add(externalAccount);
	}

	/// <summary>
	/// Повертає бітову маску підключених провайдерів.
	/// </summary>
	/// <returns>Маска підключених провайдерів.</returns>
	public Provider ToProviderMask()
	{
		Provider value = Provider.None;

		foreach (UserExternalAccount account in ExternalAccounts)
		{
			value |= account.ProviderIdentity.Provider;
		}

		return value;
	}
}
