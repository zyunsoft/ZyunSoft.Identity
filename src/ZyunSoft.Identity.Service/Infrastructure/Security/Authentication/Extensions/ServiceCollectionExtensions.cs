using Microsoft.AspNetCore.Authentication;

namespace ZyunSoft.Identity.Service.Infrastructure.Security.Authentication.Extensions;

/// <summary>
/// Розширення для реєстрації session authentication.
/// </summary>
internal static class ServiceCollectionExtensions
{
	internal static IServiceCollection AddSessionAuthenticationDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		_ = services.AddAuthentication(options =>
			{
				options.DefaultAuthenticateScheme = SessionAuthenticationDefaults.Scheme;
				options.DefaultChallengeScheme = SessionAuthenticationDefaults.Scheme;
				options.DefaultForbidScheme = SessionAuthenticationDefaults.Scheme;
			})
			.AddScheme<AuthenticationSchemeOptions, SessionAuthenticationHandler>(
				SessionAuthenticationDefaults.Scheme,
				_ => { });

		return services;
	}
}
