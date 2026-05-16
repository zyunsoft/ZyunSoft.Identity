using ZyunSoft.Identity.Service.Domain.Shared.Exceptions;

namespace ZyunSoft.Identity.Service.Domain.AuthFlow.Exceptions;

/// <summary>
/// Виняток, коли auth flow не знайдено.
/// </summary>
public sealed class AuthFlowNotFoundException : DomainException;
