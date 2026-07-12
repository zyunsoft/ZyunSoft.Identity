using ZyunSoft.Identity.Service.SharedKernel.Enums;

namespace ZyunSoft.Identity.Service.Localization.CurrentLanguage;

/// <summary>
/// Дає поточну мову запиту.
/// </summary>
public interface ICurrentLanguageContext
{
	/// <summary>
	/// Поточна мова.
	/// </summary>
	Language Current { get; }
}
