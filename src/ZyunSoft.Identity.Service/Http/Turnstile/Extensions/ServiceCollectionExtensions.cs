using System.Net;

namespace ZyunSoft.Identity.Service.Http.Turnstile.Extensions;

/// <summary>
/// Реєстрація Cloudflare Turnstile.
/// </summary>
internal static class ServiceCollectionExtensions
{
	private const string EnabledKey = "TURNSTILE_ENABLED";
	private const string SiteKeyKey = "TURNSTILE_SITE_KEY";
	private const string SecretKeyKey = "TURNSTILE_SECRET_KEY";

	/// <summary>
	/// Додає залежності Turnstile.
	/// </summary>
	/// <param name="services">Колекція сервісів.</param>
	/// <param name="configuration">Конфігурація застосунку.</param>
	/// <returns>Оновлена колекція сервісів.</returns>
	internal static IServiceCollection AddTurnstileDependencies(this IServiceCollection services, IConfiguration configuration)
	{
		ArgumentNullException.ThrowIfNull(services);
		ArgumentNullException.ThrowIfNull(configuration);

		TurnstileOptions options = new()
		{
			Enabled = bool.TryParse(configuration[EnabledKey], out var enabled) && enabled,
			SiteKey = configuration[SiteKeyKey],
			SecretKey = configuration[SecretKeyKey]
		};
		if (options.Enabled
			&& (string.IsNullOrWhiteSpace(options.SiteKey) || string.IsNullOrWhiteSpace(options.SecretKey)))
		{
			throw new InvalidOperationException(
				$"{SiteKeyKey} and {SecretKeyKey} must be configured when {EnabledKey} is enabled.");
		}

		_ = services.AddSingleton(options);
		_ = services.AddHttpClient("Turnstile", client =>
		{
			client.BaseAddress = new Uri("https://challenges.cloudflare.com/");
			client.DefaultRequestVersion = HttpVersion.Version20;
		});
		_ = services.AddScoped<TurnstileVerificationService>();
		return services;
	}
}
