using Microsoft.Extensions.DependencyInjection;

using ZyunSoft.Identity.Service.Features.Session.Delivery.Persistence.Extensions;

namespace ZyunSoft.Identity.Service.Features.Session.Delivery.Extensions;

internal static class ServiceCollectionExtensions
{
	internal static IServiceCollection AddSessionTerminationDeliveryDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		return services.AddSessionTerminationDeliveryPersistenceDependencies();
	}
}
