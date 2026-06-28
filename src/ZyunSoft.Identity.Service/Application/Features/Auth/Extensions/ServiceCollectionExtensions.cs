namespace ZyunSoft.Identity.Service.Application.Features.Auth.Extensions;

/// <summary>
/// Розширення для реєстрації auth feature-залежностей application-шару.
/// </summary>
internal static class ServiceCollectionExtensions
{
	/// <summary>
	/// Додає auth feature-залежності application-шару.
	/// </summary>
	internal static IServiceCollection AddApplicationFeaturesAuthDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		return services;
	}
}
