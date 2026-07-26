using Microsoft.Extensions.Logging;

using StackExchange.Redis;

namespace ZyunSoft.Identity.Service.Platform.Messaging.Redis;

/// <summary>Передає короткі realtime-події між екземплярами сервісу через Redis.</summary>
public sealed class RedisPubSub(
	IConnectionMultiplexer connectionMultiplexer,
	ILogger<RedisPubSub> logger)
{
	private static readonly Action<ILogger, string, Exception?> PublishFailed = LoggerMessage.Define<string>(
		LogLevel.Warning,
		new EventId(1, nameof(PublishFailed)),
		"Не вдалося опублікувати realtime-подію в Redis-канал {Channel}.");
	private static readonly Action<ILogger, string, Exception?> UnsubscribeFailed = LoggerMessage.Define<string>(
		LogLevel.Debug,
		new EventId(2, nameof(UnsubscribeFailed)),
		"Не вдалося відписатися від Redis-каналу {Channel} під час зупинки.");
	private readonly ISubscriber subscriber = connectionMultiplexer.GetSubscriber();

	/// <summary>Публікує повідомлення в канал.</summary>
	public async Task PublishAsync(string channel, string message, CancellationToken cancellationToken = default)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(channel);
		ArgumentException.ThrowIfNullOrWhiteSpace(message);
		cancellationToken.ThrowIfCancellationRequested();
		try
		{
			_ = await subscriber.PublishAsync(RedisChannel.Literal(channel), message);
		}
		catch (RedisException exception)
		{
			PublishFailed(logger, channel, exception);
		}
	}

	/// <summary>Підписує callback на канал.</summary>
	public async Task SubscribeAsync(
		string channel,
		Action<string> handler,
		CancellationToken cancellationToken = default)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(channel);
		ArgumentNullException.ThrowIfNull(handler);
		cancellationToken.ThrowIfCancellationRequested();
		await subscriber.SubscribeAsync(RedisChannel.Literal(channel), (_, value) => handler(value.ToString()));
	}

	/// <summary>Прибирає всі підписки цього з'єднання на канал.</summary>
	public async Task UnsubscribeAsync(string channel)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(channel);
		try
		{
			await subscriber.UnsubscribeAsync(RedisChannel.Literal(channel));
		}
		catch (RedisException exception)
		{
			UnsubscribeFailed(logger, channel, exception);
		}
	}
}
