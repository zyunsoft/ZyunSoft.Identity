using ZyunSoft.Identity.Service.Domain.AuthFlow;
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
	public override async Task<AuthFlow?> FindByIdAsync(AuthFlowId id, CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(id);

		AuthFlowModel? model = await authFlowCache.FindByIdAsync(id.Value, cancellationToken);
		if (model is null)
		{
			return null;
		}

		return AuthFlowMapper.ToDomain(model);
	}

	/// <inheritdoc />
	public override async Task<AuthFlow?> FindByIpAndProjectIdAsync(
		IpAddress ipAddress,
		ProjectId projectId,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(ipAddress);
		ArgumentNullException.ThrowIfNull(projectId);

		AuthFlowModel? model = await authFlowCache.FindByIpAndProjectIdAsync(ipAddress, projectId, cancellationToken);
		if (model is null)
		{
			return null;
		}

		return AuthFlowMapper.ToDomain(model);
	}

	/// <inheritdoc />
	public override async Task<AuthFlowId> SaveAsync(
		AuthFlowData data,
		AuthFlowId? id = null,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(data);

		AuthFlowId actualId = id ?? AuthFlowId.NewId();
		AuthFlowModel model = AuthFlowMapper.ToModel(data, actualId);
		await authFlowCache.StoreAsync(model, cancellationToken);
		return actualId;
	}

	/// <inheritdoc />
	public override Task DeleteAsync(AuthFlowId id, CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(id);

		return authFlowCache.RemoveByIdAsync(id.Value, cancellationToken);
	}
}
