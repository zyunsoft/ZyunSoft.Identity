using ZyunSoft.Identity.Service.Domain.Shared.Exceptions;

namespace ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.Fingerprint.Exceptions;

/// <summary>
/// Фінгерпрінт не може бути порожнім або містити лише пробіли.
/// </summary>
public sealed class FingerprintEmptyException : DomainException;
