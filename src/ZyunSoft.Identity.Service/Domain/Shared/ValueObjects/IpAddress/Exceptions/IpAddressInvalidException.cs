using ZyunSoft.Identity.Service.Domain.Shared.Exceptions;

namespace ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.IpAddress.Exceptions;

/// <summary>
/// IP-адреса має некоректний формат.
/// </summary>
public sealed class IpAddressInvalidException : DomainException;
