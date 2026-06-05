using ZyunSoft.Identity.Service.Domain.AuthFlow;

namespace ZyunSoft.Identity.Service.Infrastructure.Persistence.Tables.AuthFlows.Extensions;

/// <summary>
/// Розширення для реєстрації auth flow-залежностей.
/// </summary>
internal static class ServiceCollectionExtensions
{
	internal static IServiceCollection AddPersistenceTablesAuthFlowsDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		_ = services.AddSingleton<AuthFlowCache>();
		_ = services.AddScoped<AuthFlowRepository, AuthFlowPersistence>();

		return services;
	}
}
