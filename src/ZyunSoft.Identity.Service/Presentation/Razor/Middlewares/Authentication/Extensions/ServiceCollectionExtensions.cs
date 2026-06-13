using Microsoft.AspNetCore.Authentication;

using ZyunSoft.Identity.Service.Presentation.Razor.Constants;

namespace ZyunSoft.Identity.Service.Presentation.Razor.Middlewares.Authentication.Extensions;

/// <summary>
/// Розширення для реєстрації authentication.
/// </summary>
internal static class ServiceCollectionExtensions
{
	internal static IServiceCollection AddRazorAuthenticationDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		_ = services.AddAuthentication()
			.AddScheme<AuthenticationSchemeOptions, AuthenticationHandler>(AuthenticationDefaults.Scheme, _ => { });

		return services;
	}
}
