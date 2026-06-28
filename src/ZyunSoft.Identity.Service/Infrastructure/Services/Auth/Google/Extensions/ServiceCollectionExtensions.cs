using ZyunSoft.Identity.Service.Application.Features.Auth.Services;

namespace ZyunSoft.Identity.Service.Infrastructure.Services.Auth.Google.Extensions;

/// <summary>
/// Розширення для реєстрації Google auth-залежностей.
/// </summary>
internal static class ServiceCollectionExtensions
{
	/// <summary>
	/// Додає Google auth-залежності.
	/// </summary>
	internal static IServiceCollection AddInfrastructureServicesAuthGoogleDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		_ = services.AddHttpContextAccessor();
		_ = services.AddSingleton<IGoogleAuthService, GoogleAuthService>();

		return services;
	}
}
