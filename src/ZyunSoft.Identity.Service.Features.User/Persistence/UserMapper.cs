using ZyunSoft.Identity.Service.Features.User.ExternalAccount.Persistence;
using ZyunSoft.Identity.Service.Features.User.Permissions;
using ZyunSoft.Identity.Service.Features.User.Permissions.Enums;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.Nickname;

namespace ZyunSoft.Identity.Service.Features.User.Persistence;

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
	internal static User ToDomain(UserModel model)
	{
		ArgumentNullException.ThrowIfNull(model);

		return new User(
			new UserId(model.Id),
			new UserData(
				new UserExternalId(model.ExternalId),
				new Nickname(model.Nickname),
				new UserPermissions((UserAccessRight)model.Permissions),
				model.CreatedAt,
				model.UpdatedAt,
				model.TotpSecret,
				model.ExternalAccounts.Select(UserExternalAccountMapper.ToDomain)));
	}

	/// <summary>
	/// Перетворює доменний агрегат у модель для вставки.
	/// </summary>
	/// <param name="data">Дані користувача.</param>
	/// <returns>Модель для вставки.</returns>
	internal static UserDataModel ToDataModel(UserData data)
	{
		ArgumentNullException.ThrowIfNull(data);

		return new UserDataModel
		{
			ExternalId = data.ExternalId.Value,
			Nickname = data.Nickname.Value,
			Permissions = (long)data.Permissions.Value,
			TotpSecret = data.ProtectedTotpSecret,
			CreatedAt = data.CreatedAt,
			UpdatedAt = data.UpdatedAt,
			ExternalAccounts = [.. data.ExternalAccounts.Select(UserExternalAccountMapper.ToModel)]
		};
	}

	internal static UserModel ToModel(UserDataModel model, long id)
	{
		ArgumentNullException.ThrowIfNull(model);

		return new UserModel
		{
			Id = id,
			ExternalId = model.ExternalId,
			Nickname = model.Nickname,
			Permissions = model.Permissions,
			TotpSecret = model.TotpSecret,
			CreatedAt = model.CreatedAt,
			UpdatedAt = model.UpdatedAt,
			ExternalAccounts = model.ExternalAccounts
		};
	}
}
