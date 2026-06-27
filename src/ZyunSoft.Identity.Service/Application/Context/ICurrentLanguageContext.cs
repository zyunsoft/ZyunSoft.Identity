using ZyunSoft.Identity.Service.Domain.Shared.Enums;

namespace ZyunSoft.Identity.Service.Application.Context;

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
