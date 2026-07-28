using ZyunSoft.Identity.Service.SharedKernel.Exceptions;

namespace ZyunSoft.Identity.Service.Features.User.Permissions.Exceptions;

/// <summary>Виникає, коли користувач не має права на дію.</summary>
public sealed class UserPermissionDeniedException : DomainException;
