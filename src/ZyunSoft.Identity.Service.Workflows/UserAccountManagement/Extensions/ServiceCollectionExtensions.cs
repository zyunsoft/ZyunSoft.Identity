using Microsoft.Extensions.DependencyInjection;

using ZyunSoft.Identity.Service.Workflows.UserAccountManagement.UserDeletionDelivery;
using ZyunSoft.Identity.Service.Workflows.UserAccountManagement.UserNicknameDelivery;
using ZyunSoft.Identity.Service.Workflows.UserAccountManagement.UserTwoFactorDelivery.Extensions;

namespace ZyunSoft.Identity.Service.Workflows.UserAccountManagement.Extensions;

/// <summary>Реєстрація workflow видалення облікового запису.</summary>
internal static class ServiceCollectionExtensions
{
	/// <summary>Додає workflow видалення облікового запису.</summary>
	/// <param name="services">Колекція сервісів.</param>
	/// <returns>Оновлена колекція сервісів.</returns>
	internal static IServiceCollection AddUserAccountManagementWorkflows(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		_ = services.AddScoped<DeleteUserAccountWorkflow>();
		_ = services.AddScoped<ChangeOwnNicknameWorkflow>();
		_ = services.AddScoped<UserTwoFactorAuthenticationWorkflow>();
		_ = services.AddScoped<UserManagementWorkflow>();
		_ = services.AddScoped<EnqueueUserDeletionDeliveriesWorkflow>();
		_ = services.AddScoped<ProcessUserDeletionDeliveryWorkflow>();
		_ = services.AddScoped<EnqueueUserNicknameChangedDeliveriesWorkflow>();
		_ = services.AddScoped<ProcessUserNicknameChangedDeliveryWorkflow>();
		_ = services.AddUserTwoFactorDeliveryWorkflows();
		return services;
	}
}
