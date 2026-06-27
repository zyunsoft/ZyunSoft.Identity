using ZyunSoft.Identity.Service.Domain.Shared.Enums;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.Nickname;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.ProviderIdentity;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.UserExternalId;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.UserId;
using ZyunSoft.Identity.Service.Domain.User.Entities.ExternalAccount;
using ZyunSoft.Identity.Service.Domain.User.ValueObjects.Permissions;

namespace ZyunSoft.Identity.Service.Domain.User;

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
		return new User(new UserId(0), new UserData(UserExternalId.NewId(), nickname, permissions));
	}

	/// <summary>
	/// Змінює нікнейм користувача.
	/// </summary>
	public void ChangeNickname(Nickname nickname)
	{
		ArgumentNullException.ThrowIfNull(nickname);
		Data.Nickname = nickname;
	}

	/// <summary>
	/// Оновлює права користувача.
	/// </summary>
	public void UpdatePermissions(UserPermissions permissions)
	{
		ArgumentNullException.ThrowIfNull(permissions);
		Data.Permissions = permissions;
	}

	/// <summary>
	/// Додає зовнішній акаунт користувача.
	/// </summary>
	public void LinkProvider(Provider provider, string providerId)
	{
		ProviderIdentity providerIdentity = new(provider, providerId);
		UserExternalAccount externalAccount = new(Id, providerIdentity);

		if (Data.ExternalAccounts.Any(existing => existing.MatchesProvider(provider, providerId)))
		{
			return;
		}

		Data.ExternalAccountsMutable.Add(externalAccount);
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

		return Data.ExternalAccountsMutable.Remove(externalAccount);
	}

	/// <summary>
	/// Перевіряє, чи прив'язаний зовнішній акаунт.
	/// </summary>
	public bool HasProvider(Provider provider, string providerId)
	{
		return Data.ExternalAccounts.Any(account => account.MatchesProvider(provider, providerId));
	}

}
