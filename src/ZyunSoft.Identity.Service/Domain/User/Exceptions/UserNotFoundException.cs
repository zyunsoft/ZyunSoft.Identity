using ZyunSoft.Identity.Service.Domain.Shared.Exceptions;

namespace ZyunSoft.Identity.Service.Domain.User.Exceptions;

/// <summary>
/// Викидається, коли користувача не знайдено.
/// </summary>
public sealed class UserNotFoundException : DomainException;
