namespace ZyunSoft.Identity.Service.Infrastructure.Configuration.Authentication.Extensions;

/// <summary>
/// Розширення для реєстрації authentication configuration-залежностей.
/// </summary>
internal static class ServiceCollectionExtensions
{
	private const string ProjectExternalIdKey = "IDENTITY_PROJECT_EXTERNAL_ID";

	/// <summary>
	/// Додає authentication configuration-залежності.
	/// </summary>
	/// <param name="services">Колекція сервісів.</param>
	/// <param name="configuration">Конфігурація застосунку.</param>
	/// <returns>Колекція сервісів.</returns>
	internal static IServiceCollection AddAuthenticationConfigurationDependencies(
		this IServiceCollection services,
		IConfiguration configuration)
	{
		ArgumentNullException.ThrowIfNull(services);
		ArgumentNullException.ThrowIfNull(configuration);

		_ = services.AddOptions<AuthenticationEnvironmentOptions>()
			.Configure(options =>
			{
				var value = configuration[ProjectExternalIdKey];
				if (!Guid.TryParse(value, out Guid projectExternalId))
				{
					throw new InvalidOperationException(
						$"Змінна середовища '{ProjectExternalIdKey}' має містити коректний GUID.");
				}

				options.ProjectExternalId = projectExternalId;
			})
			.Validate(options => options.ProjectExternalId != Guid.Empty)
			.ValidateOnStart();

		return services;
	}
}
