using ZyunSoft.Identity.Service.Http.Extensions;
using ZyunSoft.Identity.Service.Platform.Extensions;

namespace ZyunSoft.Identity.Service.Extensions;

/// <summary>
/// Розширення для підключення залежностей застосунку на рівні pipeline.
/// </summary>
public static class ApplicationBuilderExtensions
{
	/// <summary>
	/// Підключає pipeline залежностей сервісу ідентифікації.
	/// </summary>
	/// <param name="app">Веб-застосунок.</param>
	/// <returns>Оновлений веб-застосунок.</returns>
	public static WebApplication UseIdentityServiceDependencies(this WebApplication app)
	{
		ArgumentNullException.ThrowIfNull(app);

		_ = app.UseHttpDependencies();
		_ = app.MapIdentityHealthChecks(app.Environment);

		return app;
	}
}
