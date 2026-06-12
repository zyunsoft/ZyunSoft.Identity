using ZyunSoft.Identity.Service.Domain.AuthFlow;
using ZyunSoft.Identity.Service.Domain.AuthFlow.Exceptions;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.AuthFlowId;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.IpAddress;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.ProjectId;

namespace ZyunSoft.Identity.Service.Infrastructure.Persistence.AuthFlows;

/// <summary>
/// Persistence-реалізація для auth flow.
/// </summary>
internal sealed class AuthFlowPersistence(AuthFlowCache authFlowCache) : AuthFlowRepository
{
	/// <inheritdoc />
	public override async Task<AuthFlowAggregate> GetByIdAsync(AuthFlowIdVO id, CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(id);

		AuthFlowModel? model = await authFlowCache.FindByIdAsync(id.Value, cancellationToken) ?? throw new AuthFlowNotFoundException();
		return AuthFlowMapper.ToDomain(model);
	}

	/// <inheritdoc />
	public override async Task<AuthFlowAggregate> GetByIpAndProjectIdAsync(
		IpAddressVO ipAddress,
		ProjectIdVO projectId,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(ipAddress);
		ArgumentNullException.ThrowIfNull(projectId);

		AuthFlowModel? model = await authFlowCache.FindByIpAndProjectIdAsync(ipAddress, projectId, cancellationToken)
			?? throw new AuthFlowNotFoundException();
		return AuthFlowMapper.ToDomain(model);
	}

	/// <inheritdoc />
	public override async Task SaveAsync(AuthFlowAggregate authFlow, CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(authFlow);

		AuthFlowModel model = AuthFlowMapper.ToModel(authFlow);
		await authFlowCache.StoreAsync(model, cancellationToken);
	}
}
