using ZyunSoft.Identity.Service.SharedKernel.Exceptions;

namespace ZyunSoft.Identity.Service.Features.AuthFlow.Exceptions;

/// <summary>
/// Некоректний стан auth flow.
/// </summary>
public sealed class AuthFlowInvalidStateException : DomainException;
