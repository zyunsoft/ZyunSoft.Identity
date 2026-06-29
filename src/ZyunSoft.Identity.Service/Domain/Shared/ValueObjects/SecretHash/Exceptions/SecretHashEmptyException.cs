using ZyunSoft.Identity.Service.Domain.Shared.Exceptions;

namespace ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.SecretHash.Exceptions;

/// <summary>
/// Хеш секрету не може бути порожнім або містити лише пробіли.
/// </summary>
public sealed class SecretHashEmptyException : DomainException;
