using System.Globalization;

using ZyunSoft.Identity.ApiClient.Contracts.Constants;
using ZyunSoft.Identity.Service.Application.Context;
using ZyunSoft.Identity.Service.Domain.Shared.Enums;

namespace ZyunSoft.Identity.Service.Infrastructure.Context.CurrentLanguage;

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
