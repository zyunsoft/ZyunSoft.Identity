using ZyunSoft.Identity.Service.Domain.Shared.Exceptions;

namespace ZyunSoft.Identity.Service.Domain.Session.Exceptions;

/// <summary>
/// Виняток для некоректного терміну дії сесії.
/// </summary>
public sealed class SessionExpiresAtInvalidException : DomainException;
