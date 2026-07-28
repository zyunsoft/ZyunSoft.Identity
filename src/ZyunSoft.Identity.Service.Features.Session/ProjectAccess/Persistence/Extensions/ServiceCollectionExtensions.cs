using Microsoft.Extensions.DependencyInjection;

namespace ZyunSoft.Identity.Service.Features.Session.ProjectAccess.Persistence.Extensions;

/// <summary>Реєстрація persistence історії доступів до проєктів.</summary>
internal static class ServiceCollectionExtensions
{
	internal static IServiceCollection AddUserProjectAccessPersistenceDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		_ = services.AddScoped<UserProjectAccessRepository, UserProjectAccessPersistence>();
		return services;
	}
}
