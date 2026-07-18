using Microsoft.Extensions.DependencyInjection;

namespace ZyunSoft.Identity.Service.SharedKernel.Extensions;

/// <summary>
/// Реєстрація залежностей SharedKernel.
/// </summary>
public static class ServiceCollectionExtensions
{
	/// <summary>
	/// Реєструє залежності SharedKernel.
	/// </summary>
	/// <param name="services">Колекція сервісів.</param>
	/// <returns>Оновлена колекція сервісів.</returns>
	public static IServiceCollection AddSharedKernelDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		return services;
	}
}
