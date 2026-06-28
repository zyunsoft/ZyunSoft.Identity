using ZyunSoft.Identity.Service.Domain.Shared.Exceptions;

namespace ZyunSoft.Identity.Service.Domain.User.Exceptions;

/// <summary>
/// Викидається, коли намагаються видалити останній спосіб входу користувача.
/// </summary>
public sealed class UserLastProviderRemovalException : DomainException;
