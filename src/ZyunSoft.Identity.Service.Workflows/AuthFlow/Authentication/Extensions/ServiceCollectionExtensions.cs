using Microsoft.Extensions.DependencyInjection;

namespace ZyunSoft.Identity.Service.Workflows.AuthFlow.Authentication.Extensions;

internal static class ServiceCollectionExtensions
{
	internal static IServiceCollection AddAuthFlowAuthenticationWorkflowDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		_ = services.AddScoped<StartAuthenticationWorkflow>();
		_ = services.AddScoped<CompleteAuthenticationWorkflow>();
		_ = services.AddScoped<ConfirmAuthenticationWorkflow>();

		return services;
	}
}
