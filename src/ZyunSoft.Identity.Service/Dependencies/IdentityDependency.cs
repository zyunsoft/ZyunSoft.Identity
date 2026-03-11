namespace ZyunSoft.Identity.Service.Dependencies;

/// <summary>
/// Розширення для реєстрації залежностей сервісу аутентифікації та авторизації
/// </summary>
public static class IdentityDependency
{
	/// <summary>
	/// Реєструє залежності для сервісу аутентифікації та авторизації
	/// </summary>
	/// <param name="services"></param>
	/// <param name="configuration"></param>
	/// <returns></returns>
	public static IServiceCollection AddIdentityService(this IServiceCollection services, IConfiguration configuration)
	{
		return services
			.AddApplicationServices()
			.AddInfrastructureServices(configuration);
	}

	private static IServiceCollection AddApplicationServices(this IServiceCollection services)
	{
		return services;
	}

	private static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
	{
		return services
			.AddIdentityLocalization()
			.AddPersistentDataProtection(configuration);
	}
}
