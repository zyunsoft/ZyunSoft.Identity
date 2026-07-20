using Microsoft.AspNetCore.Authentication;

using ZyunSoft.Identity.Service.Http.Authentication.Project;
using ZyunSoft.Identity.Service.Http.Authentication.Session;

namespace ZyunSoft.Identity.Service.Http.Authentication.Extensions;

internal static class ServiceCollectionExtensions
{
	internal static IServiceCollection AddHttpAuthenticationDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		_ = services.AddAuthentication()
			.AddScheme<AuthenticationSchemeOptions, ProjectAuthenticationHandler>(
				ProjectAuthenticationDefaults.Scheme,
				_ => { });
		_ = services.AddScoped<SessionAuthenticator>();
		return services;
	}
}
