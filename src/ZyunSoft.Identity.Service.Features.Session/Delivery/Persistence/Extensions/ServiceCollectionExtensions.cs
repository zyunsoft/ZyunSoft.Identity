using Microsoft.Extensions.DependencyInjection;

namespace ZyunSoft.Identity.Service.Features.Session.Delivery.Persistence.Extensions;

internal static class ServiceCollectionExtensions
{
	internal static IServiceCollection AddSessionTerminationDeliveryPersistenceDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		_ = services.AddScoped<SessionTerminationDeliveryRepository, SessionTerminationDeliveryPersistence>();
		return services;
	}
}
