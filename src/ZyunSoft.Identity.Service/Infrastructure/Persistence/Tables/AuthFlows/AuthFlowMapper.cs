using System.Net;

using ZyunSoft.Identity.Service.Domain.AuthFlow;
using ZyunSoft.Identity.Service.Domain.AuthFlow.Enums;
using ZyunSoft.Identity.Service.Domain.AuthFlow.ValueObjects.Secret;
using ZyunSoft.Identity.Service.Domain.Shared.Enums;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.AuthFlowId;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.IpAddress;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.Nickname;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.ProjectId;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.ProviderIdentity;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.UserId;

namespace ZyunSoft.Identity.Service.Infrastructure.Persistence.Tables.AuthFlows;

/// <summary>
/// Мапер auth flow.
/// </summary>
internal static class AuthFlowMapper
{
	internal static AuthFlowAggregate ToDomain(AuthFlowModel model)
	{
		ArgumentNullException.ThrowIfNull(model);

		return new AuthFlowAggregate(
			new AuthFlowIdVO(model.Id),
			new ProjectIdVO(model.ProjectId),
			new IpAddressVO(model.IpAddress.ToString()),
			(AuthFlowType)model.Type,
			(AuthFlowStatus)model.Status,
			new AuthFlowSecretVO(model.Secret),
			model.Provider.HasValue && model.ProviderId is not null
				? new ProviderIdentityVO((Provider)model.Provider.Value, model.ProviderId)
				: null,
			model.UserId.HasValue ? new UserIdVO(model.UserId.Value) : null,
			model.Nickname is not null ? new NicknameVO(model.Nickname) : null,
			model.CreatedAt,
			model.ExpiresAt);
	}

	internal static AuthFlowModel ToModel(AuthFlowAggregate authFlow)
	{
		ArgumentNullException.ThrowIfNull(authFlow);

		return new AuthFlowModel
		{
			Id = authFlow.Id.Value,
			ProjectId = authFlow.ProjectId.Value,
			IpAddress = IPAddress.Parse(authFlow.IpAddress.Value),
			Type = (long)authFlow.Type,
			Status = (long)authFlow.Status,
			Secret = authFlow.Secret.Value,
			Provider = authFlow.ProviderIdentity is null ? null : (long)authFlow.ProviderIdentity.Provider,
			ProviderId = authFlow.ProviderIdentity?.ProviderId,
			UserId = authFlow.UserId?.Value,
			Nickname = authFlow.Nickname?.Value,
			CreatedAt = authFlow.CreatedAt,
			ExpiresAt = authFlow.ExpiresAt
		};
	}
}
