using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.Nickname;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.UserExternalId;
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
}
