using System.Globalization;
using System.Net;
using System.Text.Json;

using Microsoft.Extensions.Options;

using StackExchange.Redis;

using ZyunSoft.Identity.Service.Platform.Cache;
using ZyunSoft.Identity.Service.Platform.Cache.Redis;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.IpAddress;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.ProjectId;

namespace ZyunSoft.Identity.Service.Features.AuthFlow.Persistence;

/// <summary>
/// Кеш для auth flow.
/// </summary>
internal sealed class AuthFlowCache(
	IConnectionMultiplexer connectionMultiplexer,
	JsonSerializerOptions jsonSerializerOptions,
	IOptions<CacheOptions> cacheOptions)
	: RedisCache<AuthFlowModel>(connectionMultiplexer, jsonSerializerOptions, cacheOptions)
{
	internal Task<AuthFlowModel?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default)
	{
		return GetModelAsync(ComposeIdKey(id), cancellationToken);
	}

	internal Task<AuthFlowModel?> FindByIpAndProjectIdAsync(
		IpAddress ipAddress,
		ProjectId projectId,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(ipAddress);
		ArgumentNullException.ThrowIfNull(projectId);

		return GetModelByAliasAsync(ComposeIpProjectKey(ipAddress, projectId), "authflows:id:", cancellationToken);
	}

	internal async Task StoreAsync(AuthFlowModel model, CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(model);

		TimeSpan timeToLive = model.ExpiresAt - DateTimeOffset.UtcNow;

		if (timeToLive <= TimeSpan.Zero)
		{
			await RemoveEntityAsync(model, cancellationToken);
			return;
		}

		await StoreEntityAsync(model, timeToLive, cancellationToken);
	}

	internal Task RemoveByIdAsync(Guid id, CancellationToken cancellationToken = default)
	{
		return RemoveModelAsync(ComposeIdKey(id), cancellationToken);
	}

	private string ComposeIdKey(Guid id)
	{
		return ComposeKey($"authflows:id:{id:D}".ToLowerInvariant());
	}

	private string ComposeIpProjectKey(IpAddress ipAddress, ProjectId projectId)
	{
		return ComposeIpProjectKey(ipAddress.Address, projectId.Value);
	}

	private string ComposeIpProjectKey(IPAddress ipAddress, long projectId)
	{
		ArgumentNullException.ThrowIfNull(ipAddress);

		return ComposeKey(
			$"authflows:ip:{ipAddress}:{projectId.ToString(CultureInfo.InvariantCulture)}");
	}

	protected override string? GetAliasValue(AuthFlowModel model)
	{
		ArgumentNullException.ThrowIfNull(model);

		return model.Id.ToString("D");
	}

	protected override IEnumerable<string> GetAliases(AuthFlowModel model)
	{
		ArgumentNullException.ThrowIfNull(model);

		return [ComposeIpProjectKey(model.IpAddress, model.ProjectId)];
	}

	protected override string GetModelKey(AuthFlowModel model)
	{
		ArgumentNullException.ThrowIfNull(model);

		return ComposeIdKey(model.Id);
	}
}
