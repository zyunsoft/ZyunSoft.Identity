using Microsoft.Extensions.DependencyInjection;

using ZyunSoft.Identity.Service.Features.AuthFlow.Delivery.Persistence.Extensions;

namespace ZyunSoft.Identity.Service.Features.AuthFlow.Delivery.Extensions;

internal static class ServiceCollectionExtensions
{
	internal static IServiceCollection AddAuthFlowDeliveryDependencies(this IServiceCollection services)
	{
		return services.AddAuthFlowDeliveryPersistenceDependencies();
	}
}
