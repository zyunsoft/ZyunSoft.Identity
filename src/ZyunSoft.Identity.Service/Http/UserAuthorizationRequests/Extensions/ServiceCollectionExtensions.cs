namespace ZyunSoft.Identity.Service.Http.UserAuthorizationRequests.Extensions;

/// <summary>Реєстрація оновлень запитів на авторизацію.</summary>
internal static class ServiceCollectionExtensions
{
	/// <summary>Додає залежності WebSocket-оновлень запитів.</summary>
	internal static IServiceCollection AddUserAuthorizationRequestWebSocketDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);
		_ = services.AddSingleton<UserAuthorizationRequestWebSocketNotifier>();
		_ = services.AddHostedService(provider => provider.GetRequiredService<UserAuthorizationRequestWebSocketNotifier>());
		return services;
	}
}
