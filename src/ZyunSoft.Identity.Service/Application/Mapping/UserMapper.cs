using ZyunSoft.Identity.ApiClient.Contracts.Dtos.User;
using ZyunSoft.Identity.Service.Domain.User;

namespace ZyunSoft.Identity.Service.Application.Mapping;

/// <summary>
/// Мапер користувача у DTO.
/// </summary>
internal static class UserMapper
{
	/// <summary>
	/// Перетворює доменний користувач у DTO.
	/// </summary>
	/// <param name="user">Доменний агрегат користувача.</param>
	/// <returns>DTO користувача.</returns>
	internal static UserDto ToDto(UserAggregate user)
	{
		ArgumentNullException.ThrowIfNull(user);

		return new UserDto(
			user.Id.Value,
			user.ExternalId.Value,
			user.Nickname.Value,
			(long)user.Permissions.Value,
			[.. user.ExternalAccounts.Select(account => new UserExternalAccountDto(
				(long)account.ProviderIdentity.Provider,
				account.ProviderIdentity.ProviderId))]);
	}
}
