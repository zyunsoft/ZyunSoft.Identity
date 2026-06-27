using ZyunSoft.Identity.Service.Domain.Shared.Enums;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.ProviderIdentity;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.UserId;
using ZyunSoft.Identity.Service.Domain.User.Entities.ExternalAccount;

namespace ZyunSoft.Identity.Service.Infrastructure.Persistence.Users.Stores.ExternalAccount;

/// <summary>
/// Мапер зовнішніх акаунтів користувача.
/// </summary>
internal static class UserExternalAccountMapper
{
	internal static UserExternalAccount ToDomain(UserExternalAccountModel model)
	{
		ArgumentNullException.ThrowIfNull(model);

		return new UserExternalAccount(
			new UserId(model.UserId),
			new ProviderIdentity((Provider)model.Provider, model.ProviderId));
	}

	internal static UserExternalAccountModel ToModel(UserExternalAccount entity)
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
