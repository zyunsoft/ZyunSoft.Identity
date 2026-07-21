namespace ZyunSoft.Identity.Service.Http.AuthFlow.Extensions;

internal static class ServiceCollectionExtensions
{
	internal static IServiceCollection AddAuthFlowWebSocketDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);
		_ = services.AddSingleton<AuthFlowWebSocketNotifier>();
		_ = services.AddHostedService(provider => provider.GetRequiredService<AuthFlowWebSocketNotifier>());
		return services;
	}
}
