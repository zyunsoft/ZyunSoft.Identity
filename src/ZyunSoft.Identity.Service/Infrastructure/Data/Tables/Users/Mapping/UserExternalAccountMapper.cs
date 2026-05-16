using ZyunSoft.Identity.Service.Domain.Shared.Enums;
using ZyunSoft.Identity.Service.Domain.User.Entities.ExternalAccount;
using ZyunSoft.Identity.Service.Domain.User.Entities.ExternalAccount.ValueObjects.Identity;
using ZyunSoft.Identity.Service.Domain.User.ValueObjects.Id;
using ZyunSoft.Identity.Service.Infrastructure.Data.Tables.Users.Models;

namespace ZyunSoft.Identity.Service.Infrastructure.Data.Tables.Users.Mapping;

/// <summary>
/// Мапер зовнішніх акаунтів користувача.
/// </summary>
internal static class UserExternalAccountMapper
{
	/// <summary>
	/// Перетворює модель у доменну сутність.
	/// </summary>
	/// <param name="model">Модель зовнішнього акаунта.</param>
	/// <returns>Доменна сутність.</returns>
	internal static UserExternalAccountEntity ToDomain(UserExternalAccountModel model)
	{
		ArgumentNullException.ThrowIfNull(model);

		return new UserExternalAccountEntity(
			new UserIdVO(model.UserId),
			new UserExternalAccountIdentityVO((Provider)model.Provider, model.ProviderId));
	}

	/// <summary>
	/// Перетворює доменну сутність у модель.
	/// </summary>
	/// <param name="entity">Доменна сутність.</param>
	/// <returns>Модель для persistence.</returns>
	internal static UserExternalAccountModel ToModel(UserExternalAccountEntity entity)
	{
		ArgumentNullException.ThrowIfNull(entity);

		return new UserExternalAccountModel
		{
			UserId = entity.UserId.Value,
			Provider = (long)entity.Account.Provider,
			ProviderId = entity.Account.ProviderId
		};
	}
}
