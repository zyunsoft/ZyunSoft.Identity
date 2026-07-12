using System.Globalization;

using Microsoft.AspNetCore.Localization;

using ZyunSoft.Identity.Service.Localization.CurrentLanguage;

namespace ZyunSoft.Identity.Service.Localization.Extensions;

/// <summary>
/// Розширення для реєстрації presentation-локалізації.
/// </summary>
internal static class ServiceCollectionExtensions
{
	private const string DefaultLanguage = "uk";

	internal static IServiceCollection AddPresentationLocalizationDependencies(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		string[] supportedCultures = [DefaultLanguage, "en"];

		_ = services.AddLocalization();
		_ = services.AddSingleton<ICurrentLanguageContext, CurrentLanguageContext>();
		_ = services.Configure<RequestLocalizationOptions>(options =>
		{
			CultureInfo[] cultures = [.. supportedCultures.Select(static culture => new CultureInfo(culture))];

			_ = options.SetDefaultCulture(DefaultLanguage)
				.AddSupportedCultures(supportedCultures)
				.AddSupportedUICultures(supportedCultures);

			options.DefaultRequestCulture = new(DefaultLanguage);
			options.SupportedCultures = cultures;
			options.SupportedUICultures = cultures;
			options.FallBackToParentCultures = true;
			options.FallBackToParentUICultures = true;
			options.RequestCultureProviders =
			[
				new CookieRequestCultureProvider(),
				new AcceptLanguageHeaderRequestCultureProvider()
			];
		});

		return services;
	}
}
