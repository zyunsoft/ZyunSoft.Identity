using ZyunSoft.Identity.Service.SharedKernel.Exceptions;

namespace ZyunSoft.Identity.Service.SharedKernel.ValueObjects.IpAddress.Exceptions;

/// <summary>
/// IP-адреса має некоректний формат.
/// </summary>
public sealed class IpAddressInvalidException : DomainException;
