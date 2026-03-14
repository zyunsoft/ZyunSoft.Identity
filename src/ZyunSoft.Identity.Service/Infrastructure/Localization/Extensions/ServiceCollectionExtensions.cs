using System.Globalization;

using Microsoft.AspNetCore.Localization;

namespace ZyunSoft.Identity.Service.Infrastructure.Localization.Extensions;

internal static class ServiceCollectionExtensions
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
