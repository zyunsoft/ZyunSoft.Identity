using Microsoft.Extensions.DependencyInjection;

namespace ZyunSoft.Identity.Service.Features.Session.Renewal.Extensions;

internal static class ServiceCollectionExtensions
{
	internal static IServiceCollection AddSessionRenewalDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		_ = services.AddScoped<RenewSession>();
		return services;
	}
}
