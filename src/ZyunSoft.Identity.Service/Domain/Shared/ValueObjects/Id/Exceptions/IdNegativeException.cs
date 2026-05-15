using ZyunSoft.Identity.Service.Domain.Shared.Exceptions;

namespace ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.Id.Exceptions;

/// <summary>
/// Ідентифікатор не може бути від'ємним.
/// </summary>
public sealed class IdNegativeException : DomainException;
