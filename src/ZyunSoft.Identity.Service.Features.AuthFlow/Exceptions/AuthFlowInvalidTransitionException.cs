using ZyunSoft.Identity.Service.SharedKernel.Exceptions;

namespace ZyunSoft.Identity.Service.Features.AuthFlow.Exceptions;

/// <summary>
/// Виникає при недопустимому переході auth flow.
/// </summary>
public sealed class AuthFlowInvalidTransitionException : DomainException;
