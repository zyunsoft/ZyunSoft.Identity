using ZyunSoft.Identity.Service.SharedKernel.Exceptions;

namespace ZyunSoft.Identity.Service.Features.AuthFlow.Exceptions;

/// <summary>
/// Виняток для некоректної дати завершення auth flow.
/// </summary>
public sealed class AuthFlowExpiresAtInvalidException : DomainException;
