using ZyunSoft.Identity.Service.Domain.Shared.Exceptions;

namespace ZyunSoft.Identity.Service.Domain.Session.Exceptions;

/// <summary>
/// Виняток, коли сесію не знайдено.
/// </summary>
public sealed class SessionNotFoundException : DomainException;
