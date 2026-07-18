using Microsoft.Extensions.DependencyInjection;

namespace ZyunSoft.Identity.Service.Features.AuthFlow.Persistence.Extensions;

/// <summary>
/// Реєстрація Redis persistence AuthFlow.
/// </summary>
internal static class ServiceCollectionExtensions
{
	internal static IServiceCollection AddAuthFlowPersistenceDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		_ = services.AddSingleton<AuthFlowCache>();
		_ = services.AddScoped<AuthFlowRepository, AuthFlowPersistence>();

		return services;
	}
}
