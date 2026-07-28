using Microsoft.Extensions.DependencyInjection;

using ZyunSoft.Identity.Service.Features.Session.ProjectAccess.Persistence.Extensions;

namespace ZyunSoft.Identity.Service.Features.Session.ProjectAccess.Extensions;

/// <summary>Реєстрація історії доступів до проєктів.</summary>
internal static class ServiceCollectionExtensions
{
	internal static IServiceCollection AddUserProjectAccessDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);
		return services.AddUserProjectAccessPersistenceDependencies();
	}
}
