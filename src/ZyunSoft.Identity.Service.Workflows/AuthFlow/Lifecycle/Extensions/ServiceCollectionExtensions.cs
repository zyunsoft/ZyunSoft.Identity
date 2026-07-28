using Microsoft.Extensions.DependencyInjection;

namespace ZyunSoft.Identity.Service.Workflows.AuthFlow.Lifecycle.Extensions;

internal static class ServiceCollectionExtensions
{
	internal static IServiceCollection AddAuthFlowLifecycleWorkflowDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		_ = services.AddScoped<CancelAuthFlowWorkflow>();
		_ = services.AddScoped<ExpireAuthFlowWorkflow>();
		_ = services.AddScoped<RenewAuthFlowWorkflow>();

		return services;
	}
}
