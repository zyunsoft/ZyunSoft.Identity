using ZyunSoft.Identity.Service.SharedKernel.Exceptions;

namespace ZyunSoft.Identity.Service.Features.Session.Exceptions;

/// <summary>
/// Виняток, коли користувач намагається видалити поточну сесію.
/// </summary>
public sealed class CurrentSessionDeletionNotAllowedException : DomainException;
