using ZyunSoft.Identity.Service.SharedKernel.Enums;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.ProviderIdentity;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.UserId;

namespace ZyunSoft.Identity.Service.Features.User.ExternalAccount.Persistence;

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
