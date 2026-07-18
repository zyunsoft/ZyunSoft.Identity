using ZyunSoft.Identity.Service.SharedKernel.Exceptions;

namespace ZyunSoft.Identity.Service.Features.AuthFlow.Exceptions;

/// <summary>
/// Виникає, коли auth flow прострочений.
/// </summary>
public sealed class AuthFlowExpiredException : DomainException;
