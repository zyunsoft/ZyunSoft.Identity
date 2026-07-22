using System.Net.WebSockets;

using ZyunSoft.Identity.Service.Razor.Middlewares.Authentication;

namespace ZyunSoft.Identity.Service.Http.UserAuthorizationRequests;

/// <summary>Надає користувачу WebSocket-канал запитів на авторизацію.</summary>
internal static class UserAuthorizationRequestWebSocketEndpoint
{
	/// <summary>Приймає з'єднання лише від автентифікованого користувача.</summary>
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
		await notifier.SubscribeAsync(context.User.GetRequiredUserId().Value, socket, cancellationToken);
	}
}
