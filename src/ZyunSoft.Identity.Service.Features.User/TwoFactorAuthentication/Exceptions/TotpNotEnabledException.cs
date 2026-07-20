using ZyunSoft.Identity.Service.SharedKernel.Exceptions;

namespace ZyunSoft.Identity.Service.Features.User.TwoFactorAuthentication.Exceptions;

/// <summary>
/// Виняток, коли для користувача не увімкнено TOTP.
/// </summary>
public sealed class TotpNotEnabledException : DomainException;
