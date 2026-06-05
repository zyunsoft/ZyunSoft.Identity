using ZyunSoft.Identity.Service.Domain.Shared.Enums;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.ProviderIdentity;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.UserId;
using ZyunSoft.Identity.Service.Domain.User.Entities.ExternalAccount;
using ZyunSoft.Identity.Service.Infrastructure.Persistence.Tables.Users.Models;

namespace ZyunSoft.Identity.Service.Infrastructure.Persistence.Tables.Users.Mapping;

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
			new ProviderIdentityVO((Provider)model.Provider, model.ProviderId));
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
			Provider = (long)entity.ProviderIdentity.Provider,
			ProviderId = entity.ProviderIdentity.ProviderId
		};
	}
}
