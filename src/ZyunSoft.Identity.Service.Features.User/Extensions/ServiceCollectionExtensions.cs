using Microsoft.Extensions.DependencyInjection;

using ZyunSoft.Identity.Service.Features.User.NicknameReservation.Extensions;
using ZyunSoft.Identity.Service.Features.User.Persistence.Extensions;

namespace ZyunSoft.Identity.Service.Features.User.Extensions;

internal static class ServiceCollectionExtensions
{
	internal static IServiceCollection AddUserDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);
		return services
			.AddUserPersistenceDependencies()
			.AddNicknameReservationDependencies();
	}
}
