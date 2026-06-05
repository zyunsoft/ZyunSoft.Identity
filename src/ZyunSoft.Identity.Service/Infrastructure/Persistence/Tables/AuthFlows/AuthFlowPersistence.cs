using ZyunSoft.Identity.Service.Domain.AuthFlow;
using ZyunSoft.Identity.Service.Domain.AuthFlow.Exceptions;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.AuthFlowId;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.IpAddress;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.ProjectId;

namespace ZyunSoft.Identity.Service.Infrastructure.Persistence.Tables.AuthFlows;

/// <summary>
/// Persistence-реалізація для auth flow.
/// </summary>
internal sealed class AuthFlowPersistence(AuthFlowCache authFlowCache) : AuthFlowRepository
{
	/// <inheritdoc />
	public override async Task<AuthFlowAggregate> GetByIdAsync(AuthFlowIdVO id)
	{
		ArgumentNullException.ThrowIfNull(id);

		AuthFlowModel? model = await authFlowCache.FindByIdAsync(id.Value) ?? throw new AuthFlowNotFoundException();
		return AuthFlowMapper.ToDomain(model);
	}

	/// <inheritdoc />
	public override async Task<AuthFlowAggregate> GetByIpAndProjectIdAsync(IpAddressVO ipAddress, ProjectIdVO projectId)
	{
		ArgumentNullException.ThrowIfNull(ipAddress);
		ArgumentNullException.ThrowIfNull(projectId);

		AuthFlowModel? model = await authFlowCache.FindByIpAndProjectIdAsync(ipAddress, projectId) ?? throw new AuthFlowNotFoundException();
		return AuthFlowMapper.ToDomain(model);
	}

	/// <inheritdoc />
	public override async Task SaveAsync(AuthFlowAggregate authFlow)
	{
		ArgumentNullException.ThrowIfNull(authFlow);

		AuthFlowModel model = AuthFlowMapper.ToModel(authFlow);
		await authFlowCache.StoreAsync(model);
	}
}
