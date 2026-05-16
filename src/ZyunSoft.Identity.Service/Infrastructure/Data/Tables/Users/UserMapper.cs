using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.Nickname;
using ZyunSoft.Identity.Service.Domain.User;
using ZyunSoft.Identity.Service.Domain.User.ValueObjects.Permissions;
using ZyunSoft.Identity.Service.Domain.User.ValueObjects.UserExternalId;
using ZyunSoft.Identity.Service.Domain.User.ValueObjects.UserId;

namespace ZyunSoft.Identity.Service.Infrastructure.Data.Tables.Users;

/// <summary>
/// Мапер між persistence-моделлю та доменним агрегатом користувача.
/// </summary>
internal static class UserMapper
{
	/// <summary>
	/// Перетворює модель з БД у доменний агрегат.
	/// </summary>
	/// <param name="model">Модель з БД.</param>
	/// <returns>Доменний агрегат користувача.</returns>
	internal static UserAggregate ToDomain(UserModel model)
	{
		ArgumentNullException.ThrowIfNull(model);

		return new UserAggregate(
			new UserId(model.Id),
			new UserExternalId(model.ExternalId),
			new NicknameValueObject(model.Nickname),
			new UserPermissionsValueObject((UserPermissions)model.Permissions));
	}

	/// <summary>
	/// Перетворює доменний агрегат у модель для збереження.
	/// </summary>
	/// <param name="user">Доменний агрегат користувача.</param>
	/// <returns>Модель для БД.</returns>
	internal static UserModel ToModel(UserAggregate user)
	{
		ArgumentNullException.ThrowIfNull(user);

		return new UserModel(
			user.Id.Value,
			user.ExternalId.Value,
			user.Nickname.Value,
			(long)user.Permissions.Value);
	}
}
