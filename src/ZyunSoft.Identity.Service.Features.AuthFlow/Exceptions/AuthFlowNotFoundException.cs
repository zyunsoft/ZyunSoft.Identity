using ZyunSoft.Identity.Service.SharedKernel.Exceptions;

namespace ZyunSoft.Identity.Service.Features.AuthFlow.Exceptions;

/// <summary>
/// Виникає, коли auth flow не знайдено.
/// </summary>
public sealed class AuthFlowNotFoundException : DomainException;
