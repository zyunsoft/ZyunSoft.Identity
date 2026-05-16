using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.Fingerprint;

namespace ZyunSoft.Identity.Service.Domain.Project.ValueObjects.Fingerprint;

/// <summary>
/// Фінгерпрінт проєкта.
/// </summary>
public sealed record ProjectFingerprintVO : FingerprintVO
{
	/// <summary>
	/// Створює фінгерпрінт проєкта з валідацією.
	/// </summary>
	/// <param name="value">Рядкове значення фінгерпрінта.</param>
	public ProjectFingerprintVO(string value) : base(value)
	{
	}
}
