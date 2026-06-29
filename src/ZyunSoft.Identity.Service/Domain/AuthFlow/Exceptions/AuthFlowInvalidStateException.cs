using ZyunSoft.Identity.Service.Domain.Shared.Exceptions;

namespace ZyunSoft.Identity.Service.Domain.AuthFlow.Exceptions;

/// <summary>
/// Некоректний стан auth flow.
/// </summary>
public sealed class AuthFlowInvalidStateException : DomainException;
