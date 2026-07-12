using ZyunSoft.Identity.Service.SharedKernel.Exceptions;

namespace ZyunSoft.Identity.Service.Features.Session.Exceptions;

/// <summary>
/// Виняток, коли сесію не знайдено.
/// </summary>
public sealed class SessionNotFoundException : DomainException;
