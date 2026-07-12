using ZyunSoft.Identity.Service.SharedKernel.Exceptions;

namespace ZyunSoft.Identity.Service.Features.User.Permissions.Exceptions;

/// <summary>
/// Викидається, коли права користувача містять невідомі біти.
/// </summary>
public sealed class PermissionsInvalidException : DomainException;
