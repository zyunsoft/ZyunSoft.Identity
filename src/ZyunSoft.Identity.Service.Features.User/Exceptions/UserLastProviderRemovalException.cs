using ZyunSoft.Identity.Service.SharedKernel.Exceptions;

namespace ZyunSoft.Identity.Service.Features.User.Exceptions;

/// <summary>
/// Викидається, коли намагаються видалити останній спосіб входу користувача.
/// </summary>
public sealed class UserLastProviderRemovalException : DomainException;
