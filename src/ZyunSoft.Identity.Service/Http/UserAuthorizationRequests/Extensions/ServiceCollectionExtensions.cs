namespace ZyunSoft.Identity.Service.Http.UserAuthorizationRequests.Extensions;

/// <summary>Реєструє WebSocket-оновлення адресних запитів авторизації.</summary>
internal static class ServiceCollectionExtensions
{
	/// <summary>Додає залежності WebSocket-каналу адресних запитів.</summary>
	internal static IServiceCollection AddUserAuthorizationRequestWebSocketDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);
		_ = services.AddSingleton<UserAuthorizationRequestWebSocketNotifier>();
		_ = services.AddHostedService(provider => provider.GetRequiredService<UserAuthorizationRequestWebSocketNotifier>());
		return services;
	}
}
