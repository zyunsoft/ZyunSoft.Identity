using ZyunSoft.Identity.Service.Application.Features.Auth.ByProject;
using ZyunSoft.Identity.Service.Application.Features.AuthFlow.Create;

namespace ZyunSoft.Identity.Service.Application.Extensions;

internal static class ServiceCollectionExtensions
{
	internal static IServiceCollection AddApplicationDependencies(this IServiceCollection services)
	{
		_ = services.AddTransient<AuthByProjectUseCase>();
		_ = services.AddTransient<AuthFlowCreateUseCase>();

		return services;
	}
}
