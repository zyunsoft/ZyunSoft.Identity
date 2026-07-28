using Microsoft.Extensions.DependencyInjection;

using ZyunSoft.Identity.Service.Features.User.DeletionDelivery.Persistence.Extensions;

namespace ZyunSoft.Identity.Service.Features.User.DeletionDelivery.Extensions;

internal static class ServiceCollectionExtensions
{
	internal static IServiceCollection AddUserDeletionDeliveryDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);
		return services.AddUserDeletionDeliveryPersistenceDependencies();
	}
}
