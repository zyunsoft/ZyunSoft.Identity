using ZyunSoft.Identity.Service.SharedKernel.Exceptions;

namespace ZyunSoft.Identity.Service.Features.User.Exceptions;

/// <summary>
/// Вказаний зовнішній провайдер не підключено до жодного користувача.
/// </summary>
public sealed class UserProviderNotLinkedException : DomainException;
