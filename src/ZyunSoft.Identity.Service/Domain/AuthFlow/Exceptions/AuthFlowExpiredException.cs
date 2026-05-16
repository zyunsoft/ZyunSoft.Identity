using ZyunSoft.Identity.Service.Domain.Shared.Exceptions;

namespace ZyunSoft.Identity.Service.Domain.AuthFlow.Exceptions;

/// <summary>
/// Виняток для простроченого auth flow.
/// </summary>
public sealed class AuthFlowExpiredException : DomainException;
