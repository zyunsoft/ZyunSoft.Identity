using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.Fingerprint;

namespace ZyunSoft.Identity.Service.Domain.Session.ValueObjects.Fingerprint;

/// <summary>
/// Фінгерпрінт сесії.
/// </summary>
public sealed record SessionFingerprintVO : FingerprintVO
{
	/// <summary>
	/// Створює фінгерпрінт сесії.
	/// </summary>
	/// <param name="value">Рядкове значення фінгерпрінта.</param>
	public SessionFingerprintVO(string value) : base(value)
	{
	}
}
