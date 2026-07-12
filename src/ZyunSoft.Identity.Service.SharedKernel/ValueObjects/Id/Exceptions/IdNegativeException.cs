using ZyunSoft.Identity.Service.SharedKernel.Exceptions;

namespace ZyunSoft.Identity.Service.SharedKernel.ValueObjects.Id.Exceptions;

/// <summary>
/// Ідентифікатор не може бути від'ємним.
/// </summary>
public sealed class IdNegativeException : DomainException;
