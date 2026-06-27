using System.Globalization;

using Microsoft.Extensions.Options;

using StackExchange.Redis;

using ZyunSoft.Identity.Service.Application.Features.User.Services;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.Nickname;
using ZyunSoft.Identity.Service.Domain.User;
using ZyunSoft.Identity.Service.Infrastructure.Cache;

namespace ZyunSoft.Identity.Service.Infrastructure.Services.User.NicknameReservation;

/// <summary>
/// Redis-сервіс резервації нікнеймів користувачів.
/// </summary>
public sealed class RedisUserNicknameReservationService(
	UserRepository userRepository,
	IConnectionMultiplexer connectionMultiplexer,
	IOptions<CacheOptions> cacheOptions) : UserNicknameReservationService(userRepository)
{
	private const string ReleaseScript = """
		if redis.call('get', KEYS[1]) == ARGV[1] then
			return redis.call('del', KEYS[1])
		end
		return 0
		""";

	private const string RenewScript = """
		if redis.call('get', KEYS[1]) == ARGV[1] then
			return redis.call('pexpire', KEYS[1], ARGV[2])
		end
		return 0
		""";

	/// <inheritdoc />
	public override async Task<bool> TryReserveAsync(
		Nickname nickname,
		Guid authFlowId,
		TimeSpan timeToLive,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(nickname);
		cancellationToken.ThrowIfCancellationRequested();

		if (timeToLive <= TimeSpan.Zero)
		{
			return false;
		}

		IDatabase database = connectionMultiplexer.GetDatabase();
		RedisKey key = BuildKey(nickname.Value);
		RedisValue value = authFlowId.ToString("D", CultureInfo.InvariantCulture);

		return await database.StringSetAsync(key, value, timeToLive, When.NotExists);
	}

	/// <inheritdoc />
	public override async Task<bool> RenewAsync(
		Nickname nickname,
		Guid authFlowId,
		TimeSpan timeToLive,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(nickname);
		cancellationToken.ThrowIfCancellationRequested();

		if (timeToLive <= TimeSpan.Zero)
		{
			return false;
		}

		IDatabase database = connectionMultiplexer.GetDatabase();
		RedisKey key = BuildKey(nickname.Value);
		RedisValue value = authFlowId.ToString("D", CultureInfo.InvariantCulture);
		RedisValue ttlMilliseconds = ((long)timeToLive.TotalMilliseconds).ToString(CultureInfo.InvariantCulture);

		return (long)await database.ScriptEvaluateAsync(
			RenewScript,
			[key],
			[value, ttlMilliseconds]) > 0;
	}

	/// <inheritdoc />
	public override async Task<bool> ReleaseAsync(
		Nickname nickname,
		Guid authFlowId,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(nickname);
		cancellationToken.ThrowIfCancellationRequested();

		IDatabase database = connectionMultiplexer.GetDatabase();
		RedisKey key = BuildKey(nickname.Value);
		RedisValue value = authFlowId.ToString("D", CultureInfo.InvariantCulture);

		return (long)await database.ScriptEvaluateAsync(
			ReleaseScript,
			[key],
			[value]) > 0;
	}

	/// <inheritdoc />
	public override async Task<bool> IsReservedAsync(Nickname nickname, CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(nickname);
		cancellationToken.ThrowIfCancellationRequested();

		IDatabase database = connectionMultiplexer.GetDatabase();
		return await database.KeyExistsAsync(BuildKey(nickname.Value));
	}

	private RedisKey BuildKey(string nickname)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(nickname);

		var normalizedNickname = nickname.Trim().ToLowerInvariant();
		var key = $"users:nickname:reservation:{normalizedNickname}";
		return cacheOptions.Value.ComposeKey(key);
	}
}
