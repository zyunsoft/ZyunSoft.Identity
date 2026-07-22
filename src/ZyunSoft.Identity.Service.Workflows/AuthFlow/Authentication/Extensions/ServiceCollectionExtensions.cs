using Microsoft.Extensions.DependencyInjection;

namespace ZyunSoft.Identity.Service.Workflows.AuthFlow.Authentication.Extensions;

internal static class ServiceCollectionExtensions
{
	internal static IServiceCollection AddAuthFlowAuthenticationWorkflowDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		_ = services.AddScoped<StartAuthenticationWorkflow>();
		_ = services.AddScoped<StartUserAuthorizationRequestWorkflow>();
		_ = services.AddScoped<CompleteAuthenticationWorkflow>();
		_ = services.AddScoped<ContinueAuthenticatedAuthFlowWorkflow>();
		_ = services.AddScoped<GetAuthFlowConfirmationStatusWorkflow>();
		_ = services.AddScoped<ConfirmIdentityAuthenticationWorkflow>();
		_ = services.AddScoped<ConfirmAuthenticationWorkflow>();
		_ = services.AddScoped<GetUserAuthorizationRequestsWorkflow>();
		_ = services.AddScoped<ApproveUserAuthorizationRequestWorkflow>();
		_ = services.AddScoped<RejectUserAuthorizationRequestWorkflow>();

		return services;
	}
}
