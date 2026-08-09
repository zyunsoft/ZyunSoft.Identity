using Microsoft.Extensions.DependencyInjection;

namespace ZyunSoft.Identity.Service.Workflows.UserAccountManagement.UserTwoFactorDelivery.Extensions;

internal static class ServiceCollectionExtensions
{
	internal static IServiceCollection AddUserTwoFactorDeliveryWorkflows(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);
		_ = services.AddScoped<EnqueueUserTwoFactorAuthenticationChangedDeliveriesWorkflow>();
		_ = services.AddScoped<ProcessUserTwoFactorAuthenticationChangedDeliveryWorkflow>();
		return services;
	}
}
