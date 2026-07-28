using Microsoft.Extensions.DependencyInjection;

using ZyunSoft.Identity.Service.Features.User.NicknameDelivery.Persistence.Extensions;

namespace ZyunSoft.Identity.Service.Features.User.NicknameDelivery.Extensions;

internal static class ServiceCollectionExtensions
{
	internal static IServiceCollection AddUserNicknameDeliveryDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);
		return services.AddUserNicknameDeliveryPersistenceDependencies();
	}
}
