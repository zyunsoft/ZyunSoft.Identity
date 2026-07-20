using Microsoft.Extensions.DependencyInjection;

namespace ZyunSoft.Identity.Service.Features.AuthFlow.Delivery.Persistence.Extensions;

internal static class ServiceCollectionExtensions
{
	internal static IServiceCollection AddAuthFlowDeliveryPersistenceDependencies(this IServiceCollection services)
	{
		_ = services.AddScoped<AuthFlowDeliveryRepository, AuthFlowDeliveryPersistence>();
		return services;
	}
}
