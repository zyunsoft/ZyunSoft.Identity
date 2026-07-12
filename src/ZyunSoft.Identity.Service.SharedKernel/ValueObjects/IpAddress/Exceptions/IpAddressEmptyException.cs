using ZyunSoft.Identity.Service.SharedKernel.Exceptions;

namespace ZyunSoft.Identity.Service.SharedKernel.ValueObjects.IpAddress.Exceptions;

/// <summary>
/// IP-адреса не може бути порожньою або містити лише пробіли.
/// </summary>
public sealed class IpAddressEmptyException : DomainException;
