using Microsoft.Extensions.DependencyInjection;

namespace ZyunSoft.Identity.Service.Features.User.DeletionDelivery.Persistence.Extensions;

internal static class ServiceCollectionExtensions
{
	internal static IServiceCollection AddUserDeletionDeliveryPersistenceDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		_ = services.AddScoped<UserDeletionDeliveryRepository, UserDeletionDeliveryPersistence>();
		return services;
	}
}
