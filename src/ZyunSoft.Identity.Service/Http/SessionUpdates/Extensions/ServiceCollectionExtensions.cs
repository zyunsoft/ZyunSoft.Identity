namespace ZyunSoft.Identity.Service.Http.SessionUpdates.Extensions;

internal static class ServiceCollectionExtensions
{
	internal static IServiceCollection AddSessionWebSocketDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);
		_ = services.AddSingleton<SessionWebSocketNotifier>();
		_ = services.AddHostedService(provider => provider.GetRequiredService<SessionWebSocketNotifier>());
		return services;
	}
}
