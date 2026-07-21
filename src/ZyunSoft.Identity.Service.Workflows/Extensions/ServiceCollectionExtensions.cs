using Microsoft.Extensions.DependencyInjection;

using ZyunSoft.Identity.Service.Features.AuthFlow.Extensions;
using ZyunSoft.Identity.Service.Features.Project.Extensions;
using ZyunSoft.Identity.Service.Features.Session.Extensions;
using ZyunSoft.Identity.Service.Features.User.Extensions;
using ZyunSoft.Identity.Service.Workflows.AuthFlow.Extensions;
using ZyunSoft.Identity.Service.Workflows.ProjectManagement.Extensions;
using ZyunSoft.Identity.Service.Workflows.SessionManagement.Extensions;
using ZyunSoft.Identity.Service.Workflows.UserAccountManagement.Extensions;
using ZyunSoft.Identity.Service.Workflows.UserNotifications.Extensions;
using ZyunSoft.Identity.Service.Workflows.UserProviderManagement.Extensions;

namespace ZyunSoft.Identity.Service.Workflows.Extensions;

/// <summary>
/// Композиція залежностей features та workflows.
/// </summary>
public static class ServiceCollectionExtensions
{
	/// <summary>
	/// Реєструє всі features і workflows сервісу.
	/// </summary>
	public static IServiceCollection AddWorkflowsDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		_ = services.AddAuthFlowFeatureDependencies();
		_ = services.AddSessionFeatureDependencies();
		_ = services.AddUserFeatureDependencies();
		_ = services.AddProjectFeatureDependencies();

		return services
			.AddAuthFlowWorkflows()
			.AddProjectManagementWorkflows()
			.AddSessionManagementWorkflows()
			.AddUserAccountManagementWorkflows()
			.AddUserNotificationWorkflows()
			.AddUserProviderManagementWorkflows();
	}
}
