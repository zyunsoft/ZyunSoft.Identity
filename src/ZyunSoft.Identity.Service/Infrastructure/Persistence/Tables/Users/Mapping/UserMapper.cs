using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.Nickname;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.UserExternalId;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.UserId;
using ZyunSoft.Identity.Service.Domain.User;
using ZyunSoft.Identity.Service.Domain.User.ValueObjects.Permissions;
using ZyunSoft.Identity.Service.Domain.User.ValueObjects.Permissions.Enums;
using ZyunSoft.Identity.Service.Infrastructure.Persistence.Tables.Users.Models;

namespace ZyunSoft.Identity.Service.Infrastructure.Persistence.Tables.Users.Mapping;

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
			new UserIdVO(model.Id),
			new UserExternalIdVO(model.ExternalId),
			new NicknameVO(model.Nickname),
			new UserPermissionsVO((UserAccessRight)model.Permissions),
			model.ExternalAccounts.Select(UserExternalAccountMapper.ToDomain));
	}

	/// <summary>
	/// Перетворює доменний агрегат у модель для збереження.
	/// </summary>
	/// <param name="user">Доменний агрегат користувача.</param>
	/// <returns>Модель для БД.</returns>
	internal static UserModel ToModel(UserAggregate user)
	{
		ArgumentNullException.ThrowIfNull(user);

		return new UserModel
		{
			Id = user.Id.Value,
			ExternalId = user.ExternalId.Value,
			Nickname = user.Nickname.Value,
			Permissions = (long)user.Permissions.Value,
			ExternalAccounts = [.. user.ExternalAccounts.Select(UserExternalAccountMapper.ToModel)]
		};
	}
}
