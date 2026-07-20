namespace ZyunSoft.Identity.Service.Razor.Services.AuthFlow.Extensions;

internal static class ServiceCollectionExtensions
{
	internal static IServiceCollection AddAuthFlowBrowserContextDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);
		_ = services.AddScoped<AuthFlowBrowserContext>();
		return services;
	}
}
