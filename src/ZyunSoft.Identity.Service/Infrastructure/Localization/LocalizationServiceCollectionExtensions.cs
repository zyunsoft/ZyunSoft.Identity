using System.Globalization;

using Microsoft.AspNetCore.Localization;

namespace ZyunSoft.Identity.Service.Infrastructure.Localization;

internal static class LocalizationServiceCollectionExtensions
{
	private const string DefaultLanguage = "uk";

	internal static IServiceCollection AddLocalizationDependencies(this IServiceCollection services)
	{
		string[] supportedCultures = [DefaultLanguage, "en"];

		_ = services.AddLocalization();

		_ = services.Configure<RequestLocalizationOptions>(options =>
		{
			CultureInfo[] cultures = [.. supportedCultures.Select(static culture => new CultureInfo(culture))];

			_ = options.SetDefaultCulture(DefaultLanguage)
				.AddSupportedCultures(supportedCultures)
				.AddSupportedUICultures(supportedCultures);

			options.DefaultRequestCulture = new RequestCulture(DefaultLanguage);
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
