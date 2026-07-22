using System.Net.WebSockets;

using ZyunSoft.Identity.Service.Razor.Middlewares.Authentication;

namespace ZyunSoft.Identity.Service.Http.UserAuthorizationRequests;

/// <summary>Надає браузеру WebSocket-канал адресних запитів поточного користувача.</summary>
internal static class UserAuthorizationRequestWebSocketEndpoint
{
	/// <summary>Приймає WebSocket лише для автентифікованого користувача.</summary>
	internal static async Task HandleAsync(
		HttpContext context,
		UserAuthorizationRequestWebSocketNotifier notifier,
		CancellationToken cancellationToken)
	{
		if (!context.WebSockets.IsWebSocketRequest)
		{
			context.Response.StatusCode = StatusCodes.Status400BadRequest;
			return;
		}

		using WebSocket socket = await context.WebSockets.AcceptWebSocketAsync();
		await notifier.SubscribeAsync(context.User.GetRequiredUserId(), socket, cancellationToken);
	}
}
