using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;

using ZyunSoft.Identity.Service.Platform.Messaging.Redis;

namespace ZyunSoft.Identity.Service.Http.UserAuthorizationRequests;

/// <summary>Повідомляє вкладки користувача про новий запит на авторизацію.</summary>
public sealed class UserAuthorizationRequestWebSocketNotifier(RedisPubSub redisPubSub) : IHostedService
{
	private const string RedisChannel = "identity:user-authorization-request:created";
	private static readonly byte[] CreatedMessage = Encoding.UTF8.GetBytes(/*lang=json,strict*/ "{\"type\":\"created\"}");
	private readonly ConcurrentDictionary<long, ConcurrentDictionary<Guid, WebSocket>> connections = new();
	private readonly Guid instanceId = Guid.NewGuid();

	/// <inheritdoc />
	public Task StartAsync(CancellationToken cancellationToken)
	{
		return redisPubSub.SubscribeAsync(RedisChannel, HandleRedisMessage, cancellationToken);
	}

	/// <inheritdoc />
	public Task StopAsync(CancellationToken cancellationToken)
	{
		return redisPubSub.UnsubscribeAsync(RedisChannel, cancellationToken);
	}

	/// <summary>Тримає з'єднання вкладки користувача відкритим.</summary>
	internal async Task SubscribeAsync(long userId, WebSocket socket, CancellationToken cancellationToken)
	{
		ArgumentOutOfRangeException.ThrowIfNegativeOrZero(userId);
		ArgumentNullException.ThrowIfNull(socket);

		Guid connectionId = Guid.NewGuid();
		ConcurrentDictionary<Guid, WebSocket> userConnections = connections.GetOrAdd(userId, _ => new());
		if (!userConnections.TryAdd(connectionId, socket))
		{
			return;
		}

		try
		{
			var buffer = new byte[128];
			while (socket.State is WebSocketState.Open or WebSocketState.CloseReceived)
			{
				WebSocketReceiveResult result = await socket.ReceiveAsync(buffer, cancellationToken);
				if (result.MessageType == WebSocketMessageType.Close)
				{
					await socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, null, CancellationToken.None);
					break;
				}
			}
		}
		catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
		{
		}
		catch (WebSocketException)
		{
		}
		finally
		{
			Remove(userId, connectionId);
		}
	}

	/// <summary>Повідомляє всі вкладки користувача про новий запит.</summary>
	public async Task NotifyCreatedAsync(long userId, CancellationToken cancellationToken = default)
	{
		await NotifyLocalAsync(userId, cancellationToken);
		await redisPubSub.PublishAsync(RedisChannel, $"{instanceId:D}:{userId}", cancellationToken);
	}

	private async Task NotifyLocalAsync(long userId, CancellationToken cancellationToken)
	{
		if (!connections.TryGetValue(userId, out ConcurrentDictionary<Guid, WebSocket>? userConnections))
		{
			return;
		}

		foreach ((Guid connectionId, WebSocket socket) in userConnections)
		{
			if (socket.State != WebSocketState.Open)
			{
				Remove(userId, connectionId);
				continue;
			}

			try
			{
				await socket.SendAsync(CreatedMessage, WebSocketMessageType.Text, true, cancellationToken);
			}
			catch (WebSocketException)
			{
				Remove(userId, connectionId);
			}
		}
	}

	private void HandleRedisMessage(string message)
	{
		var parts = message.Split(':', 2);
		if (parts.Length != 2
			|| !Guid.TryParse(parts[0], out Guid originId)
			|| originId == instanceId
			|| !long.TryParse(parts[1], out var userId))
		{
			return;
		}

		_ = NotifyLocalAsync(userId, CancellationToken.None);
	}

	private void Remove(long userId, Guid connectionId)
	{
		if (!connections.TryGetValue(userId, out ConcurrentDictionary<Guid, WebSocket>? userConnections))
		{
			return;
		}

		_ = userConnections.TryRemove(connectionId, out _);
		if (userConnections.IsEmpty)
		{
			_ = connections.TryRemove(
				new KeyValuePair<long, ConcurrentDictionary<Guid, WebSocket>>(userId, userConnections));
		}
	}
}
