using Microsoft.Extensions.DependencyInjection;

using ZyunSoft.Identity.Service.Features.AuthFlow.Delivery.Extensions;
using ZyunSoft.Identity.Service.Features.AuthFlow.Persistence.Extensions;

namespace ZyunSoft.Identity.Service.Features.AuthFlow.Extensions;

/// <summary>
/// Реєстрація залежностей AuthFlow.
/// </summary>
public static class ServiceCollectionExtensions
{
	/// <summary>Реєструє залежності feature AuthFlow.</summary>
	/// <param name="services">Колекція сервісів.</param>
	/// <returns>Оновлена колекція сервісів.</returns>
	public static IServiceCollection AddAuthFlowFeatureDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);
		return services
			.AddAuthFlowPersistenceDependencies()
			.AddAuthFlowDeliveryDependencies();
	}
}
