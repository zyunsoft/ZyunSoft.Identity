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

		_ = services.AddAuthentication(options =>
		{
			options.DefaultAuthenticateScheme = AuthenticationDefaults.Scheme;
			options.DefaultChallengeScheme = AuthenticationDefaults.Scheme;
		})
			.AddScheme<AuthenticationSchemeOptions, AuthenticationHandler>(AuthenticationDefaults.Scheme, _ => { });
		_ = services.AddAuthorizationBuilder()
			.AddPolicy(
				AuthorizationPolicies.ManageProjects,
				policy =>
				{
					policy.AuthenticationSchemes.Add(AuthenticationDefaults.Scheme);
					_ = policy.RequireAuthenticatedUser();
					_ = policy.RequireClaim(AuthenticationClaimNames.ManageProjects, bool.TrueString);
				})
			.AddPolicy(
				AuthorizationPolicies.ManageUsers,
				policy =>
				{
					policy.AuthenticationSchemes.Add(AuthenticationDefaults.Scheme);
					_ = policy.RequireAuthenticatedUser();
					_ = policy.RequireClaim(AuthenticationClaimNames.ManageUsers, bool.TrueString);
				});

		return services;
	}
}
