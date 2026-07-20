using ZyunSoft.Identity.Service.SharedKernel.Exceptions;

namespace ZyunSoft.Identity.Service.Features.User.TwoFactorAuthentication.Exceptions;

/// <summary>
/// Виняток для некоректного або недійсного коду TOTP.
/// </summary>
public sealed class TotpCodeInvalidException : DomainException;
