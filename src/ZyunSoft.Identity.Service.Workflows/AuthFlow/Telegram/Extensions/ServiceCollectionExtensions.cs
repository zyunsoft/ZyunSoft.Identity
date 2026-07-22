using Microsoft.Extensions.DependencyInjection;

namespace ZyunSoft.Identity.Service.Workflows.AuthFlow.Telegram.Extensions;

/// <summary>Реєстрація Telegram QR-workflow.</summary>
internal static class ServiceCollectionExtensions
{
	/// <summary>Додає сценарії Telegram QR-підтвердження.</summary>
	public static IServiceCollection AddAuthFlowTelegramWorkflowDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);
		_ = services.AddScoped<TelegramQrAuthenticationWorkflow>();
		_ = services.AddScoped<TelegramUserAuthorizationRequestWorkflow>();
		return services;
	}
}
