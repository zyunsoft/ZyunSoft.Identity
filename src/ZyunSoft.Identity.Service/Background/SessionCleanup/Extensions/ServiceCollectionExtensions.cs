namespace ZyunSoft.Identity.Service.Background.SessionCleanup.Extensions;

internal static class ServiceCollectionExtensions
{
	internal static IServiceCollection AddSessionCleanupBackgroundService(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		_ = services.AddHostedService<SessionCleanupBackgroundService>();
		return services;
	}
}
