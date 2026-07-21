using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;

namespace ZyunSoft.Identity.Service.Http.SessionUpdates;

/// <summary>Повідомляє браузер, що його поточну сервісну сесію завершено.</summary>
public sealed class SessionWebSocketNotifier
{
	private static readonly byte[] TerminatedMessage = Encoding.UTF8.GetBytes(/*lang=json,strict*/ "{\"type\":\"terminated\"}");
	private readonly ConcurrentDictionary<Guid, ConcurrentDictionary<Guid, WebSocket>> connections = new();

	/// <summary>Реєструє WebSocket-з'єднання поточної браузерної сесії.</summary>
	internal async Task SubscribeAsync(
		Guid sessionId,
		WebSocket socket,
		Func<Task<bool>> hasBeenTerminatedAsync,
		CancellationToken cancellationToken)
	{
		ArgumentNullException.ThrowIfNull(socket);
		ArgumentNullException.ThrowIfNull(hasBeenTerminatedAsync);

		Guid connectionId = Guid.NewGuid();
		ConcurrentDictionary<Guid, WebSocket> sessionConnections = connections.GetOrAdd(sessionId, _ => new());
		if (!sessionConnections.TryAdd(connectionId, socket))
		{
			return;
		}

		try
		{
			if (await hasBeenTerminatedAsync())
			{
				await SendTerminatedAsync(socket, cancellationToken);
				return;
			}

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
			Remove(sessionId, connectionId);
		}
	}

	/// <summary>Повідомляє всі вкладки, авторизовані зазначеною сервісною сесією.</summary>
	public async Task NotifyTerminatedAsync(Guid sessionId, CancellationToken cancellationToken = default)
	{
		if (!connections.TryGetValue(sessionId, out ConcurrentDictionary<Guid, WebSocket>? sessionConnections))
		{
			return;
		}

		foreach ((Guid connectionId, WebSocket socket) in sessionConnections)
		{
			if (socket.State != WebSocketState.Open)
			{
				Remove(sessionId, connectionId);
				continue;
			}

			try
			{
				await SendTerminatedAsync(socket, cancellationToken);
			}
			catch (WebSocketException)
			{
				Remove(sessionId, connectionId);
			}
		}
	}

	private static Task SendTerminatedAsync(WebSocket socket, CancellationToken cancellationToken)
	{
		return socket.SendAsync(TerminatedMessage, WebSocketMessageType.Text, true, cancellationToken);
	}

	private void Remove(Guid sessionId, Guid connectionId)
	{
		if (!connections.TryGetValue(sessionId, out ConcurrentDictionary<Guid, WebSocket>? sessionConnections))
		{
			return;
		}

		_ = sessionConnections.TryRemove(connectionId, out _);
		if (sessionConnections.IsEmpty)
		{
			_ = connections.TryRemove(
				new KeyValuePair<Guid, ConcurrentDictionary<Guid, WebSocket>>(sessionId, sessionConnections));
		}
	}
}
