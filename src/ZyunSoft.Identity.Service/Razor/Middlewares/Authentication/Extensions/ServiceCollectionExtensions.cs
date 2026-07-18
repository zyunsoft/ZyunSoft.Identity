using Microsoft.AspNetCore.Authentication;

using ZyunSoft.Identity.Service.Razor.Constants;

namespace ZyunSoft.Identity.Service.Razor.Middlewares.Authentication.Extensions;

/// <summary>
/// Розширення для реєстрації Razor authentication middleware.
/// </summary>
internal static class ServiceCollectionExtensions
{
	internal static IServiceCollection AddRazorAuthenticationMiddlewareDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		_ = services.AddAuthentication()
			.AddScheme<AuthenticationSchemeOptions, AuthenticationHandler>(AuthenticationDefaults.Scheme, _ => { });

		return services;
	}
}
