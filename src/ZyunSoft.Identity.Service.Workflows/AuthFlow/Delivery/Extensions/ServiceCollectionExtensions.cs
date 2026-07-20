using Microsoft.Extensions.DependencyInjection;

namespace ZyunSoft.Identity.Service.Workflows.AuthFlow.Delivery.Extensions;

internal static class ServiceCollectionExtensions
{
	internal static IServiceCollection AddAuthFlowDeliveryWorkflowDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		_ = services.AddScoped<EnqueueProjectAuthenticationDeliveryWorkflow>();
		_ = services.AddScoped<ProcessProjectAuthenticationDeliveryWorkflow>();
		return services;
	}
}
