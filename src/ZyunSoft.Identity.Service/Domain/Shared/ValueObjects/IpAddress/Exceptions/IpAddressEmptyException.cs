using ZyunSoft.Identity.Service.Domain.Shared.Exceptions;

namespace ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.IpAddress.Exceptions;

/// <summary>
/// IP-адреса не може бути порожньою або містити лише пробіли.
/// </summary>
public sealed class IpAddressEmptyException : DomainException;
