namespace ZyunSoft.Identity.Service.Razor.Services.ProjectApiTest.Extensions;

/// <summary>
/// Реєстрація залежностей перевірки API проєктів.
/// </summary>
internal static class ServiceCollectionExtensions
{
	/// <summary>
	/// Додає залежності перевірки API проєктів.
	/// </summary>
	/// <param name="services">Колекція сервісів.</param>
	/// <returns>Оновлена колекція сервісів.</returns>
	internal static IServiceCollection AddProjectApiTestDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);
		_ = services.AddScoped<ProjectApiTestClientFactory>();
		return services;
	}
}
