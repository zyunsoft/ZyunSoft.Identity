using ZyunSoft.Identity.Service.Http.AuthFlow;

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
		return app;
	}
}
