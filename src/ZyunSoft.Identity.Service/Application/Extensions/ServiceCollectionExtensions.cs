using ZyunSoft.Identity.Service.Application.Features.Auth.BySession;
using ZyunSoft.Identity.Service.Application.Features.Auth.Page;
using ZyunSoft.Identity.Service.Application.Features.AuthFlow.UpdateStatus;
using ZyunSoft.Identity.Service.Application.Features.AuthFlow.Upsert;
using ZyunSoft.Identity.Service.Application.Features.Project.ByExternalId;
using ZyunSoft.Identity.Service.Application.Features.Project.ById;

namespace ZyunSoft.Identity.Service.Application.Extensions;

internal static class ServiceCollectionExtensions
{
	internal static IServiceCollection AddApplicationDependencies(this IServiceCollection services)
	{
		_ = services.AddTransient<AuthBySessionUseCase>();
		_ = services.AddTransient<ResolveAuthPageContextUseCase>();
		_ = services.AddTransient<AuthFlowUpsertUseCase>();
		_ = services.AddTransient<UpdateAuthFlowStatusUseCase>();
		_ = services.AddTransient<GetProjectByIdUseCase>();
		_ = services.AddTransient<GetProjectByExternalIdUseCase>();

		return services;
	}
}
