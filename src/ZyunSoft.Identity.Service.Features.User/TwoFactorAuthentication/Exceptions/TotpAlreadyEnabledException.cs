using ZyunSoft.Identity.Service.SharedKernel.Exceptions;

namespace ZyunSoft.Identity.Service.Features.User.TwoFactorAuthentication.Exceptions;

/// <summary>
/// Виняток, коли TOTP уже увімкнено для користувача.
/// </summary>
public sealed class TotpAlreadyEnabledException : DomainException;
