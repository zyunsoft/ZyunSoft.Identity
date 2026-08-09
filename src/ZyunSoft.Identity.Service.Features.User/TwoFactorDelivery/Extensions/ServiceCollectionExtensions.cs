using Microsoft.Extensions.DependencyInjection;

using ZyunSoft.Identity.Service.Features.User.TwoFactorDelivery.Persistence.Extensions;

namespace ZyunSoft.Identity.Service.Features.User.TwoFactorDelivery.Extensions;

internal static class ServiceCollectionExtensions
{
	internal static IServiceCollection AddUserTwoFactorDeliveryDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);
		return services.AddUserTwoFactorDeliveryPersistenceDependencies();
	}
}
