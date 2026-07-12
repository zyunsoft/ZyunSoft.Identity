using ZyunSoft.Identity.Service.SharedKernel.Exceptions;

namespace ZyunSoft.Identity.Service.Features.AuthFlow.Exceptions;

/// <summary>
/// Виняток для простроченого auth flow.
/// </summary>
public sealed class AuthFlowExpiredException : DomainException;
