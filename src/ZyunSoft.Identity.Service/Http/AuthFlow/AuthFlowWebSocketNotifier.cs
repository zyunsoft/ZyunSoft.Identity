using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;

namespace ZyunSoft.Identity.Service.Http.AuthFlow;

/// <summary>
/// Повідомляє відкриті сторінки auth flow про зміну його стану.
/// </summary>
public sealed class AuthFlowWebSocketNotifier
{
	private static readonly byte[] UpdateMessage = Encoding.UTF8.GetBytes(/*lang=json,strict*/ "{\"type\":\"updated\"}");
	private readonly ConcurrentDictionary<Guid, ConcurrentDictionary<Guid, WebSocket>> connections = new();

	/// <summary>
	/// Тримає WebSocket-з'єднання відкритим, доки його не закриє клієнт.
	/// </summary>
	/// <param name="flowId">Ідентифікатор auth flow.</param>
	/// <param name="socket">WebSocket браузера.</param>
	/// <param name="hasBeenUpdatedAsync">Перевірка зміни flow після реєстрації з'єднання.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Завдання очікування закриття з'єднання.</returns>
	internal async Task SubscribeAsync(
		Guid flowId,
		WebSocket socket,
		Func<Task<bool>> hasBeenUpdatedAsync,
		CancellationToken cancellationToken)
	{
		ArgumentNullException.ThrowIfNull(socket);
		ArgumentNullException.ThrowIfNull(hasBeenUpdatedAsync);

		Guid connectionId = Guid.NewGuid();
		ConcurrentDictionary<Guid, WebSocket> flowConnections = connections.GetOrAdd(flowId, _ => new());
		if (!flowConnections.TryAdd(connectionId, socket))
		{
			return;
		}

		try
		{
			if (await hasBeenUpdatedAsync())
			{
				await SendUpdatedAsync(socket, cancellationToken);
				return;
			}

			var buffer = new byte[1024];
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
			Remove(flowId, connectionId);
		}
	}

	/// <summary>
	/// Надсилає браузерам повідомлення про зміну auth flow.
	/// </summary>
	/// <param name="flowId">Ідентифікатор auth flow.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Завдання надсилання повідомлення.</returns>
	internal async Task NotifyUpdatedAsync(Guid flowId, CancellationToken cancellationToken = default)
	{
		if (!connections.TryGetValue(flowId, out ConcurrentDictionary<Guid, WebSocket>? flowConnections))
		{
			return;
		}

		foreach ((Guid connectionId, WebSocket socket) in flowConnections)
		{
			if (socket.State != WebSocketState.Open)
			{
				Remove(flowId, connectionId);
				continue;
			}

			try
			{
				await SendUpdatedAsync(socket, cancellationToken);
			}
			catch (WebSocketException)
			{
				Remove(flowId, connectionId);
			}
		}
	}

	private static Task SendUpdatedAsync(WebSocket socket, CancellationToken cancellationToken)
	{
		return socket.SendAsync(UpdateMessage, WebSocketMessageType.Text, true, cancellationToken);
	}

	private void Remove(Guid flowId, Guid connectionId)
	{
		if (!connections.TryGetValue(flowId, out ConcurrentDictionary<Guid, WebSocket>? flowConnections))
		{
			return;
		}

		_ = flowConnections.TryRemove(connectionId, out _);
		if (flowConnections.IsEmpty)
		{
			_ = connections.TryRemove(new KeyValuePair<Guid, ConcurrentDictionary<Guid, WebSocket>>(flowId, flowConnections));
		}
	}
}
