using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.Fingerprint;

namespace ZyunSoft.Identity.Service.Domain.Project.ValueObjects.ProjectFingerprint;

/// <summary>
/// Фінгерпрінт проєкта.
/// </summary>
public sealed record ProjectFingerprint : FingerprintValueObject
{
	/// <summary>
	/// Створює фінгерпрінт проєкта з валідацією.
	/// </summary>
	/// <param name="value">Рядкове значення фінгерпрінта.</param>
	public ProjectFingerprint(string value) : base(value)
	{
	}
}
