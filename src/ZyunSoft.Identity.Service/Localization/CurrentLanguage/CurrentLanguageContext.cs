using System.Globalization;

using ZyunSoft.Identity.ApiClient.Contracts.Constants;
using ZyunSoft.Identity.Service.SharedKernel.Enums;

namespace ZyunSoft.Identity.Service.Localization.CurrentLanguage;

/// <summary>
/// Визначає поточну мову з request culture.
/// </summary>
public sealed class CurrentLanguageContext : ICurrentLanguageContext
{
	/// <inheritdoc />
	public Language Current => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.ToLowerInvariant() switch
	{
		LanguageCodes.English => Language.English,
		_ => Language.Ukrainian
	};
}
