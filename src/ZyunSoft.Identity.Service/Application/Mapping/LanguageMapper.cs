using ZyunSoft.Identity.ApiClient.Contracts.Constants;
using ZyunSoft.Identity.Service.Domain.Shared.Enums;

namespace ZyunSoft.Identity.Service.Application.Mapping;

/// <summary>
/// Мапер мов між контрактами API та доменом.
/// </summary>
internal static class LanguageMapper
{
	/// <summary>
	/// Перетворює код мови з контракту в доменну мову.
	/// </summary>
	/// <param name="language">Код мови.</param>
	/// <returns>Доменна мова.</returns>
	internal static Language ToDomain(string language)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(language);

		return language.Trim().ToLowerInvariant() switch
		{
			LanguageCodes.Ukrainian => Language.Ukrainian,
			LanguageCodes.English => Language.English,
			_ => throw new ArgumentOutOfRangeException(nameof(language), language, null)
		};
	}

	/// <summary>
	/// Перетворює доменну мову в константу контракту.
	/// </summary>
	/// <param name="language">Доменна мова.</param>
	/// <returns>Код мови з контракту.</returns>
	internal static string ToConstant(Language language)
	{
		return language switch
		{
			Language.Ukrainian => LanguageCodes.Ukrainian,
			Language.English => LanguageCodes.English,
			_ => throw new ArgumentOutOfRangeException(nameof(language), language, null)
		};
	}
}
