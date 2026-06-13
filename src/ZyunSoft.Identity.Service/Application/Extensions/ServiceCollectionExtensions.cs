using ZyunSoft.Identity.Service.Application.Features.Auth.ByProject;
using ZyunSoft.Identity.Service.Application.Features.Auth.BySession;
using ZyunSoft.Identity.Service.Application.Features.AuthFlow.Upsert;

namespace ZyunSoft.Identity.Service.Application.Extensions;

internal static class ServiceCollectionExtensions
{
	internal static IServiceCollection AddApplicationDependencies(this IServiceCollection services)
	{
		_ = services.AddTransient<AuthByProjectUseCase>();
		_ = services.AddTransient<AuthBySessionUseCase>();
		_ = services.AddTransient<AuthFlowUpsertUseCase>();

		return services;
	}
}
