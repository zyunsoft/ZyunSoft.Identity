using Microsoft.Extensions.DependencyInjection;

using ZyunSoft.Identity.Service.Workflows.AuthFlow.Authentication.Extensions;
using ZyunSoft.Identity.Service.Workflows.AuthFlow.Delivery.Extensions;
using ZyunSoft.Identity.Service.Workflows.AuthFlow.Lifecycle.Extensions;
using ZyunSoft.Identity.Service.Workflows.AuthFlow.Provider.Extensions;
using ZyunSoft.Identity.Service.Workflows.AuthFlow.Registration.Extensions;
using ZyunSoft.Identity.Service.Workflows.AuthFlow.Telegram.Extensions;

namespace ZyunSoft.Identity.Service.Workflows.AuthFlow.Extensions;

/// <summary>
/// Реєстрація workflow-залежностей.
/// </summary>
public static class ServiceCollectionExtensions
{
	/// <summary>
	/// Додає workflow-сервіси.
	/// </summary>
	public static IServiceCollection AddAuthFlowWorkflows(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		return services
			.AddAuthFlowAuthenticationWorkflowDependencies()
			.AddAuthFlowDeliveryWorkflowDependencies()
			.AddAuthFlowRegistrationWorkflowDependencies()
			.AddAuthFlowProviderWorkflowDependencies()
			.AddAuthFlowTelegramWorkflowDependencies()
			.AddAuthFlowLifecycleWorkflowDependencies();
	}
}
