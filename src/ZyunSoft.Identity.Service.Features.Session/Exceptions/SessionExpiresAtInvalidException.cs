using ZyunSoft.Identity.Service.SharedKernel.Exceptions;

namespace ZyunSoft.Identity.Service.Features.Session.Exceptions;

/// <summary>
/// Виняток для некоректного терміну дії сесії.
/// </summary>
public sealed class SessionExpiresAtInvalidException : DomainException;
