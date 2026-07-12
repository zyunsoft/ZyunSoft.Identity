using ZyunSoft.Identity.Service.SharedKernel.Exceptions;

namespace ZyunSoft.Identity.Service.Features.AuthFlow.Exceptions;

/// <summary>
/// Виняток, коли auth flow не знайдено.
/// </summary>
public sealed class AuthFlowNotFoundException : DomainException;
