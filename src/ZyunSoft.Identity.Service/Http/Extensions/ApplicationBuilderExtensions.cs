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
}
