using ZyunSoft.Identity.Service.Domain.Shared.Exceptions;

namespace ZyunSoft.Identity.Service.Domain.AuthFlow.Exceptions;

/// <summary>
/// Виняток для некоректної дати завершення auth flow.
/// </summary>
public sealed class AuthFlowExpiresAtInvalidException : DomainException;
