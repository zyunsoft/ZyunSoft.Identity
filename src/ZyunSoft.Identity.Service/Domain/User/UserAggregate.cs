using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.Nickname;
using ZyunSoft.Identity.Service.Domain.User.ValueObjects.Permissions;
using ZyunSoft.Identity.Service.Domain.User.ValueObjects.UserExternalId;
using ZyunSoft.Identity.Service.Domain.User.ValueObjects.UserId;

namespace ZyunSoft.Identity.Service.Domain.User;

/// <summary>
/// Агрегат користувача.
/// </summary>
public sealed class UserAggregate
{
	/// <summary>
	/// Внутрішній ідентифікатор користувача.
	/// </summary>
	public UserId Id { get; }

	/// <summary>
	/// Зовнішній UUID ідентифікатор користувача.
	/// </summary>
	public UserExternalId ExternalId { get; }

	/// <summary>
	/// Нікнейм користувача.
	/// </summary>
	public NicknameValueObject Nickname { get; private set; }

	/// <summary>
	/// Права користувача.
	/// </summary>
	public UserPermissionsValueObject Permissions { get; private set; }

	internal UserAggregate(
		UserId id,
		UserExternalId externalId,
		NicknameValueObject nickname,
		UserPermissionsValueObject permissions)
	{
		ArgumentNullException.ThrowIfNull(id);
		ArgumentNullException.ThrowIfNull(externalId);
		ArgumentNullException.ThrowIfNull(nickname);
		ArgumentNullException.ThrowIfNull(permissions);

		Id = id;
		ExternalId = externalId;
		Nickname = nickname;
		Permissions = permissions;
	}

	/// <summary>
	/// Створює нового користувача.
	/// </summary>
	/// <param name="nickname">Нікнейм користувача.</param>
	/// <param name="permissions">Права користувача.</param>
	/// <returns>Новий агрегат користувача.</returns>
	public static UserAggregate Create(NicknameValueObject nickname, UserPermissionsValueObject permissions)
	{
		return new UserAggregate(
			id: new UserId(),
			externalId: UserExternalId.NewId(),
			nickname,
			permissions);
	}

	/// <summary>
	/// Змінює нікнейм користувача.
	/// </summary>
	/// <param name="nickname">Новий нікнейм.</param>
	public void ChangeNickname(NicknameValueObject nickname)
	{
		ArgumentNullException.ThrowIfNull(nickname);
		Nickname = nickname;
	}

	/// <summary>
	/// Оновлює права користувача.
	/// </summary>
	/// <param name="permissions">Нові права.</param>
	public void UpdatePermissions(UserPermissionsValueObject permissions)
	{
		ArgumentNullException.ThrowIfNull(permissions);
		Permissions = permissions;
	}
}
