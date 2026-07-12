using ZyunSoft.Identity.Service.SharedKernel.Exceptions;

namespace ZyunSoft.Identity.Service.SharedKernel.ValueObjects.SecretHash.Exceptions;

/// <summary>
/// Хеш секрету не може бути порожнім або містити лише пробіли.
/// </summary>
public sealed class SecretHashEmptyException : DomainException;
