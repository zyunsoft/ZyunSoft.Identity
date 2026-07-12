using ZyunSoft.Identity.Service.Features.AuthFlow.Enums;
using ZyunSoft.Identity.Service.Features.AuthFlow.Secret;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.IpAddress;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.Nickname;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.ProjectId;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.ProviderIdentity;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.UserId;

using ProviderEnum = ZyunSoft.Identity.Service.SharedKernel.Enums.Provider;

namespace ZyunSoft.Identity.Service.Features.AuthFlow.Persistence;

/// <summary>
/// Мапер auth flow.
/// </summary>
internal static class AuthFlowMapper
{
	internal static AuthFlow ToDomain(AuthFlowModel model)
	{
		ArgumentNullException.ThrowIfNull(model);

		return new AuthFlow(
			new AuthFlowId(model.Id),
			new AuthFlowData(
				new ProjectId(model.ProjectId),
				new IpAddress(model.IpAddress),
				(AuthFlowType)model.Type,
				(AuthFlowStatus)model.Status,
				new AuthFlowSecret(model.Secret),
				model.Provider.HasValue && model.ProviderId is not null
					? new ProviderIdentity((ProviderEnum)model.Provider.Value, model.ProviderId)
					: null,
				model.UserId.HasValue ? new UserId(model.UserId.Value) : null,
				model.Nickname is not null ? new Nickname(model.Nickname) : null,
				model.CreatedAt,
				model.ExpiresAt));
	}

	internal static AuthFlowModel ToModel(AuthFlowData data, AuthFlowId? id = null)
	{
		ArgumentNullException.ThrowIfNull(data);

		return new AuthFlowModel
		{
			Id = (id ?? AuthFlowId.NewId()).Value,
			ProjectId = data.ProjectId.Value,
			IpAddress = data.IpAddress.Address,
			Type = (long)data.Type,
			Status = (long)data.Status,
			Secret = data.Secret.Value,
			Provider = data.ProviderIdentity is null ? null : (long)data.ProviderIdentity.Provider,
			ProviderId = data.ProviderIdentity?.ProviderId,
			UserId = data.UserId?.Value,
			Nickname = data.Nickname?.Value,
			CreatedAt = data.CreatedAt,
			ExpiresAt = data.ExpiresAt
		};
	}

	internal static AuthFlowModel ToModel(AuthFlow authFlow)
	{
		ArgumentNullException.ThrowIfNull(authFlow);
		return ToModel(authFlow.Data, authFlow.Id);
	}
}
