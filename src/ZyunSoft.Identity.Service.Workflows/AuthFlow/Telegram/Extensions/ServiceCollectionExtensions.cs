using Microsoft.Extensions.DependencyInjection;

namespace ZyunSoft.Identity.Service.Workflows.AuthFlow.Telegram.Extensions;

/// <summary>Реєстрація Telegram workflow для підтвердження запитів авторизації.</summary>
internal static class ServiceCollectionExtensions
{
	/// <summary>Додає сценарії Telegram-підтвердження адресних запитів.</summary>
	public static IServiceCollection AddAuthFlowTelegramWorkflowDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);
		_ = services.AddScoped<TelegramUserAuthorizationRequestWorkflow>();
		return services;
	}
}
