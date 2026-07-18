using System.Globalization;

using Microsoft.Extensions.Options;

using StackExchange.Redis;

using ZyunSoft.Identity.Service.Platform.Cache;
using ZyunSoft.Identity.Service.Platform.Cache.Redis;

namespace ZyunSoft.Identity.Service.Features.AuthFlow.Persistence;

/// <summary>
/// Redis-кеш auth flow.
/// </summary>
internal sealed class AuthFlowCache(
	IConnectionMultiplexer connectionMultiplexer,
	System.Text.Json.JsonSerializerOptions jsonSerializerOptions,
	IOptions<CacheOptions> cacheOptions)
	: RedisCache<AuthFlowModel>(connectionMultiplexer, jsonSerializerOptions, cacheOptions)
{
	internal Task<AuthFlowModel?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default)
	{
		return GetModelAsync(ComposeIdKey(id), cancellationToken);
	}

	internal Task<AuthFlowModel?> FindByIpAndProjectIdAsync(
		System.Net.IPAddress ipAddress,
		long projectId,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(ipAddress);
		return GetModelByAliasAsync(ComposeIpProjectKey(ipAddress, projectId), "authflows:id:", cancellationToken);
	}

	internal Task StoreAsync(AuthFlowModel model, TimeSpan timeToLive, CancellationToken cancellationToken = default)
	{
		return StoreEntityAsync(model, timeToLive, cancellationToken);
	}

	internal Task RemoveByIdAsync(Guid id, CancellationToken cancellationToken = default)
	{
		return RemoveModelAsync(ComposeIdKey(id), cancellationToken);
	}

	protected override string? GetAliasValue(AuthFlowModel model)
	{
		return model.Id.ToString("D");
	}

	protected override IEnumerable<string> GetAliases(AuthFlowModel model)
	{
		return [ComposeIpProjectKey(model.IpAddress, model.ProjectId)];
	}

	protected override string GetModelKey(AuthFlowModel model)
	{
		return ComposeIdKey(model.Id);
	}

	private string ComposeIdKey(Guid id)
	{
		return ComposeKey($"authflows:id:{id:D}".ToLowerInvariant());
	}

	private string ComposeIpProjectKey(System.Net.IPAddress ipAddress, long projectId)
	{
		return ComposeKey($"authflows:ip:{ipAddress}:{projectId.ToString(CultureInfo.InvariantCulture)}");
	}
}
