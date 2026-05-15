using ZyunSoft.Identity.Service.Domain.Shared.Exceptions;

namespace ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.ExternalId.Exceptions;

/// <summary>
/// Зовнішній UUID ідентифікатор не може бути порожнім.
/// </summary>
public sealed class ExternalIdEmptyException : DomainException;
