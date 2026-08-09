using Microsoft.Extensions.DependencyInjection;

namespace ZyunSoft.Identity.Service.Features.User.TwoFactorDelivery.Persistence.Extensions;

internal static class ServiceCollectionExtensions
{
	internal static IServiceCollection AddUserTwoFactorDeliveryPersistenceDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);
		_ = services.AddScoped<UserTwoFactorAuthenticationChangedDeliveryRepository, UserTwoFactorAuthenticationChangedDeliveryPersistence>();
		return services;
	}
}
