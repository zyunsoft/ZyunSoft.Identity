namespace ZyunSoft.Identity.Service.Background.AuthFlowCleanup.Extensions;

internal static class ServiceCollectionExtensions
{
	internal static IServiceCollection AddAuthFlowCleanupBackgroundService(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		_ = services.AddHostedService<AuthFlowCleanupBackgroundService>();
		return services;
	}
}
