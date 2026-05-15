using ZyunSoft.Identity.Service.Application.Features.Auth.ByProject;

namespace ZyunSoft.Identity.Service.Application.Extensions;

internal static class ServiceCollectionExtensions
{
	internal static IServiceCollection AddApplicationDependencies(this IServiceCollection services)
	{
		_ = services.AddTransient<AuthByProjectUseCase>();

		return services;
	}
}
