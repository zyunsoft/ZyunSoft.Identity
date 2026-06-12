using System.Globalization;
using System.Net;

using Microsoft.Extensions.Options;

using StackExchange.Redis;

using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.IpAddress;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.ProjectId;
using ZyunSoft.Identity.Service.Infrastructure.Cache;

namespace ZyunSoft.Identity.Service.Infrastructure.Persistence.Tables.AuthFlows;

/// <summary>
/// Кеш для auth flow.
/// </summary>
internal sealed class AuthFlowCache(
	IConnectionMultiplexer connectionMultiplexer,
	IOptions<CacheOptions> cacheOptions)
	: RedisCache<AuthFlowModel>(connectionMultiplexer, cacheOptions)
{
	internal Task<AuthFlowModel?> FindByIdAsync(Guid id)
	{
		var idKey = BuildAuthFlowsIdKey(id);
		return GetModelAsync(idKey);
	}

	internal Task<AuthFlowModel?> FindByIpAndProjectIdAsync(IpAddressVO ipAddress, ProjectIdVO projectId)
	{
		ArgumentNullException.ThrowIfNull(ipAddress);
		ArgumentNullException.ThrowIfNull(projectId);

		var aliasKey = BuildAuthFlowsIpProjectKey(ipAddress, projectId);
		return GetModelByAliasAsync(aliasKey, "authflows:id:");
	}

	internal async Task StoreAsync(AuthFlowModel model)
	{
		ArgumentNullException.ThrowIfNull(model);

		var idKey = BuildAuthFlowsIdKey(model.Id);
		var aliasKey = BuildAuthFlowsIpProjectKey(model.IpAddress, model.ProjectId);
		TimeSpan timeToLive = model.ExpiresAt - DateTimeOffset.UtcNow;

		if (timeToLive <= TimeSpan.Zero)
		{
			await RemoveByIdAsync(model.Id);
			await RemoveKeyAsync(aliasKey);
			return;
		}

		await Task.WhenAll(
			StoreModelAsync(idKey, model, timeToLive),
			StoreAliasAsync(aliasKey, model.Id, timeToLive));
	}

	internal Task RemoveByIdAsync(Guid id)
	{
		var idKey = BuildAuthFlowsIdKey(id);
		return RemoveKeyAsync(idKey);
	}

	private string BuildAuthFlowsIdKey(Guid id)
	{
		return ComposeKey($"authflows:id:{id:D}".ToLowerInvariant());
	}

	private string BuildAuthFlowsIpProjectKey(IpAddressVO ipAddress, ProjectIdVO projectId)
	{
		return BuildAuthFlowsIpProjectKey(IPAddress.Parse(ipAddress.Value), projectId.Value);
	}

	private string BuildAuthFlowsIpProjectKey(IPAddress ipAddress, long projectId)
	{
		ArgumentNullException.ThrowIfNull(ipAddress);

		return ComposeKey(
			$"authflows:ip:{ipAddress.ToString().ToLowerInvariant()}:{projectId.ToString(CultureInfo.InvariantCulture)}");
	}
}
