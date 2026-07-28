using Microsoft.Extensions.DependencyInjection;

namespace ZyunSoft.Identity.Service.Features.User.NicknameDelivery.Persistence.Extensions;

internal static class ServiceCollectionExtensions
{
	internal static IServiceCollection AddUserNicknameDeliveryPersistenceDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);
		_ = services.AddScoped<UserNicknameChangedDeliveryRepository, UserNicknameChangedDeliveryPersistence>();
		return services;
	}
}
