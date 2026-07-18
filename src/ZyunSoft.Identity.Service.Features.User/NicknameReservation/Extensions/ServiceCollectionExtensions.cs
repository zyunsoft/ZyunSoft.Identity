using Microsoft.Extensions.DependencyInjection;

using ZyunSoft.Identity.Service.Features.User.NicknameReservation.Infrastructure.Extensions;

namespace ZyunSoft.Identity.Service.Features.User.NicknameReservation.Extensions;

internal static class ServiceCollectionExtensions
{
	internal static IServiceCollection AddUserNicknameReservationDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);
		return services.AddUserNicknameReservationInfrastructureDependencies();
	}
}
