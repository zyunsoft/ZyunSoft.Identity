using ZyunSoft.Identity.Service.SharedKernel.Exceptions;

namespace ZyunSoft.Identity.Service.Features.User.Exceptions;

/// <summary>
/// Викидається, коли користувач не має вказаного способу входу.
/// </summary>
public sealed class UserProviderNotLinkedException : DomainException;
