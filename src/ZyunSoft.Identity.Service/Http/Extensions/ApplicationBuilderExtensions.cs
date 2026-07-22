using ZyunSoft.Identity.Service.Http.AuthFlow;
using ZyunSoft.Identity.Service.Http.SessionUpdates;
using ZyunSoft.Identity.Service.Http.UserAuthorizationRequests;

namespace ZyunSoft.Identity.Service.Http.Extensions;

/// <summary>
/// Розширення для підключення HTTP pipeline-залежностей.
/// </summary>
internal static class ApplicationBuilderExtensions
{
	/// <summary>
	/// Підключає HTTP-залежності до pipeline.
	/// </summary>
	/// <param name="app">Веб-застосунок.</param>
	/// <returns>Оновлений веб-застосунок.</returns>
	internal static WebApplication UseHttpDependencies(this WebApplication app)
	{
		ArgumentNullException.ThrowIfNull(app);

		_ = app.UseForwardedHeaders();

		return app;
	}

	/// <summary>
	/// Підключає WebSocket-канал оновлень auth flow.
	/// </summary>
	/// <param name="app">Веб-застосунок.</param>
	/// <returns>Оновлене веб-застосунок.</returns>
	internal static WebApplication MapAuthFlowWebSocketEndpoint(this WebApplication app)
	{
		ArgumentNullException.ThrowIfNull(app);
		_ = app.MapGet("/auth/{flowId:guid}/updates", AuthFlowWebSocketEndpoint.HandleAsync);
		_ = app.MapGet("/auth/{flowId:guid}/status", AuthFlowWebSocketEndpoint.GetStatusAsync);
		return app;
	}

	/// <summary>Підключає WebSocket-канал стану поточної сервісної сесії.</summary>
	internal static WebApplication MapSessionWebSocketEndpoint(this WebApplication app)
	{
		ArgumentNullException.ThrowIfNull(app);
		_ = app.MapGet("/session/updates", SessionWebSocketEndpoint.HandleAsync).RequireAuthorization();
		_ = app.MapGet("/session/status", SessionWebSocketEndpoint.GetStatus).RequireAuthorization();
		return app;
	}

	/// <summary>Підключає WebSocket-канал запитів на авторизацію користувача.</summary>
	internal static WebApplication MapUserAuthorizationRequestWebSocketEndpoint(this WebApplication app)
	{
		ArgumentNullException.ThrowIfNull(app);
		_ = app.MapGet("/authorization-requests/updates", UserAuthorizationRequestWebSocketEndpoint.HandleAsync)
			.RequireAuthorization();
		return app;
	}
}
