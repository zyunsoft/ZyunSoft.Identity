namespace ZyunSoft.Identity.Service.Razor.Services.ProjectAuthenticationTest.Extensions;

/// <summary>Реєстрація контексту тестування авторизації проєкта.</summary>
internal static class ServiceCollectionExtensions
{
	/// <summary>Додає контекст тестування авторизації проєкта.</summary>
	/// <param name="services">Колекція сервісів.</param>
	/// <returns>Оновлена колекція сервісів.</returns>
	internal static IServiceCollection AddProjectAuthenticationTestContextDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);
		_ = services.AddScoped<ProjectAuthenticationTestContext>();
		return services;
	}
}
