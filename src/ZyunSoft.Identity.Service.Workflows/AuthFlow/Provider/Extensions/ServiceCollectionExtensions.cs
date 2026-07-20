using Microsoft.Extensions.DependencyInjection;

namespace ZyunSoft.Identity.Service.Workflows.AuthFlow.Provider.Extensions;

internal static class ServiceCollectionExtensions
{
	internal static IServiceCollection AddAuthFlowProviderWorkflowDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		_ = services.AddScoped<CompleteAddProviderWorkflow>();
		_ = services.AddScoped<GetAddProviderStatusWorkflow>();
		_ = services.AddScoped<StartAddProviderWorkflow>();

		return services;
	}
}
