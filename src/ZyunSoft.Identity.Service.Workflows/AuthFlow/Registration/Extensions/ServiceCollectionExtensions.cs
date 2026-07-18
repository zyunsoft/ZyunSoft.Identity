using Microsoft.Extensions.DependencyInjection;

namespace ZyunSoft.Identity.Service.Workflows.AuthFlow.Registration.Extensions;

internal static class ServiceCollectionExtensions
{
	internal static IServiceCollection AddAuthFlowRegistrationWorkflowDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		_ = services.AddScoped<StartRegistrationWorkflow>();
		_ = services.AddScoped<CompleteRegistrationWorkflow>();
		_ = services.AddScoped<ReturnToAuthenticationWorkflow>();

		return services;
	}
}
