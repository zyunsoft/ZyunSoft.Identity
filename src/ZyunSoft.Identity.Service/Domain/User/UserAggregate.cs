using ZyunSoft.Identity.Service.Domain.Shared.Enums;
using ZyunSoft.Identity.Service.Domain.User.Entities.ExternalAccount;
using ZyunSoft.Identity.Service.Domain.User.Entities.ExternalAccount.ValueObjects.Identity;
using ZyunSoft.Identity.Service.Domain.User.ValueObjects.ExternalId;
using ZyunSoft.Identity.Service.Domain.User.ValueObjects.Id;
using ZyunSoft.Identity.Service.Domain.User.ValueObjects.Nickname;
using ZyunSoft.Identity.Service.Domain.User.ValueObjects.Permissions;

namespace ZyunSoft.Identity.Service.Domain.User;

/// <summary>
/// Агрегат користувача.
/// </summary>
public sealed class UserAggregate
{
	/// <summary>
	/// Внутрішній ідентифікатор користувача.
	/// </summary>
	public UserIdVO Id { get; }

	/// <summary>
	/// Зовнішній UUID ідентифікатор користувача.
	/// </summary>
	public UserExternalIdVO ExternalId { get; }

	/// <summary>
	/// Нікнейм користувача.
	/// </summary>
	public UserNicknameVO Nickname { get; private set; }

	/// <summary>
	/// Права користувача.
	/// </summary>
	public UserPermissionsVO Permissions { get; private set; }

	/// <summary>
	/// Зовнішні акаунти користувача.
	/// </summary>
	public IReadOnlyCollection<UserExternalAccountEntity> ExternalAccounts => externalAccounts;

	private readonly List<UserExternalAccountEntity> externalAccounts = [];

	internal UserAggregate(
		UserIdVO id,
		UserExternalIdVO externalId,
		UserNicknameVO nickname,
		UserPermissionsVO permissions,
		IEnumerable<UserExternalAccountEntity>? externalAccounts = null)
	{
		ArgumentNullException.ThrowIfNull(id);
		ArgumentNullException.ThrowIfNull(externalId);
		ArgumentNullException.ThrowIfNull(nickname);
		ArgumentNullException.ThrowIfNull(permissions);

		Id = id;
		ExternalId = externalId;
		Nickname = nickname;
		Permissions = permissions;

		if (externalAccounts is not null)
		{
			foreach (UserExternalAccountEntity externalAccount in externalAccounts)
			{
				ArgumentNullException.ThrowIfNull(externalAccount);
				this.externalAccounts.Add(externalAccount);
			}
		}
	}

	/// <summary>
	/// Створює нового користувача.
	/// </summary>
	/// <param name="nickname">Нікнейм користувача.</param>
	/// <param name="permissions">Права користувача.</param>
	/// <returns>Новий агрегат користувача.</returns>
	public static UserAggregate Create(UserNicknameVO nickname, UserPermissionsVO permissions)
	{
		return new UserAggregate(
			id: new UserIdVO(),
			externalId: UserExternalIdVO.NewId(),
			nickname,
			permissions);
	}

	/// <summary>
	/// Змінює нікнейм користувача.
	/// </summary>
	/// <param name="nickname">Новий нікнейм.</param>
	public void ChangeNickname(UserNicknameVO nickname)
	{
		ArgumentNullException.ThrowIfNull(nickname);
		Nickname = nickname;
	}

	/// <summary>
	/// Оновлює права користувача.
	/// </summary>
	/// <param name="permissions">Нові права.</param>
	public void UpdatePermissions(UserPermissionsVO permissions)
	{
		ArgumentNullException.ThrowIfNull(permissions);
		Permissions = permissions;
	}

	/// <summary>
	/// Додає зовнішній акаунт користувача.
	/// </summary>
	/// <param name="provider">Провайдер зовнішнього акаунта.</param>
	/// <param name="providerId">Ідентифікатор користувача у провайдера.</param>
	public void LinkProvider(Provider provider, string providerId)
	{
		UserExternalAccountIdentityVO account = new(provider, providerId);
		UserExternalAccountEntity externalAccount = new(Id, account);

		if (externalAccounts.Any(existing => existing.MatchesProvider(provider, providerId)))
		{
			return;
		}

		externalAccounts.Add(externalAccount);
	}

	/// <summary>
	/// Видаляє зовнішній акаунт користувача.
	/// </summary>
	/// <param name="provider">Провайдер зовнішнього акаунта.</param>
	/// <param name="providerId">Ідентифікатор користувача у провайдера.</param>
	/// <returns>True, якщо акаунт було видалено.</returns>
	public bool UnlinkProvider(Provider provider, string providerId)
	{
		UserExternalAccountEntity? externalAccount = externalAccounts.FirstOrDefault(account => account.MatchesProvider(provider, providerId));
		if (externalAccount is null)
		{
			return false;
		}

		return externalAccounts.Remove(externalAccount);
	}

	/// <summary>
	/// Перевіряє, чи прив'язаний зовнішній акаунт.
	/// </summary>
	/// <param name="provider">Провайдер зовнішнього акаунта.</param>
	/// <param name="providerId">Ідентифікатор користувача у провайдера.</param>
	/// <returns>True, якщо акаунт є.</returns>
	public bool HasProvider(Provider provider, string providerId)
	{
		return externalAccounts.Any(account => account.MatchesProvider(provider, providerId));
	}
}
