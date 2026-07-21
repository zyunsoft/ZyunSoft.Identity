using System.Net.WebSockets;

using ZyunSoft.Identity.Service.Features.Session;
using ZyunSoft.Identity.Service.Razor.Middlewares.Authentication;

namespace ZyunSoft.Identity.Service.Http.SessionUpdates;

/// <summary>Надає WebSocket-канал поточній браузерній сесії Identity.</summary>
internal static class SessionWebSocketEndpoint
{
	/// <summary>Підтверджує, що поточна браузерна сесія все ще автентифікована.</summary>
	internal static IResult GetStatus()
	{
		return Results.NoContent();
	}

	/// <summary>Приймає WebSocket лише для автентифікованої сервісної сесії.</summary>
	internal static async Task HandleAsync(
		HttpContext context,
		SessionRepository sessionRepository,
		SessionWebSocketNotifier notifier,
		CancellationToken cancellationToken)
	{
		if (!context.WebSockets.IsWebSocketRequest)
		{
			context.Response.StatusCode = StatusCodes.Status400BadRequest;
			return;
		}

		SessionId sessionId = context.User.GetRequiredSessionId();
		using WebSocket socket = await context.WebSockets.AcceptWebSocketAsync();
		await notifier.SubscribeAsync(
			sessionId.Value,
			socket,
			async () => await sessionRepository.FindByIdAsync(sessionId, cancellationToken) is null,
			cancellationToken);
	}
}
