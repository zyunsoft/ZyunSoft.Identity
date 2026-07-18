using ZyunSoft.Identity.Service.Features.AuthFlow.Exceptions;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.IpAddress;

namespace ZyunSoft.Identity.Service.Features.AuthFlow.Persistence;

/// <summary>
/// Redis-реалізація сховища auth flow.
/// </summary>
internal sealed class AuthFlowPersistence(AuthFlowCache cache) : AuthFlowRepository
{
	public override async Task<AuthFlow?> FindByIdAsync(AuthFlowId id, CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(id);
		AuthFlowModel? model = await cache.FindByIdAsync(id.Value, cancellationToken);
		return model is null ? null : AuthFlowMapper.ToDomain(model);
	}

	public override async Task<AuthFlow?> FindByIpAndProjectIdAsync(
		IpAddress ipAddress,
		ProjectId projectId,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(ipAddress);
		ArgumentNullException.ThrowIfNull(projectId);
		AuthFlowModel? model = await cache.FindByIpAndProjectIdAsync(ipAddress.Address, projectId.Value, cancellationToken);
		return model is null ? null : AuthFlowMapper.ToDomain(model);
	}

	public override async Task SaveAsync(AuthFlow flow, CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(flow);
		TimeSpan timeToLive = flow.ExpiresAt - DateTimeOffset.UtcNow;
		if (timeToLive <= TimeSpan.Zero)
		{
			throw new AuthFlowExpiredException();
		}

		await cache.StoreAsync(AuthFlowMapper.ToModel(flow), timeToLive, cancellationToken);
	}

	public override Task DeleteAsync(AuthFlowId id, CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(id);
		return cache.RemoveByIdAsync(id.Value, cancellationToken);
	}
}
