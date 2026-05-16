using ZyunSoft.Identity.Service.Domain.Shared.Exceptions;

namespace ZyunSoft.Identity.Service.Domain.User.ValueObjects.Permissions.Exceptions;

/// <summary>
/// Викидається, коли права користувача містять невідомі біти.
/// </summary>
public sealed class PermissionsInvalidException : DomainException;
