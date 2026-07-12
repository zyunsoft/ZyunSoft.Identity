using ZyunSoft.Identity.Service.SharedKernel.Exceptions;

namespace ZyunSoft.Identity.Service.Features.User.Exceptions;

/// <summary>
/// Викидається, коли користувача не знайдено.
/// </summary>
public sealed class UserNotFoundException : DomainException;
