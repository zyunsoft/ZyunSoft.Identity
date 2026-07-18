using ZyunSoft.Identity.Service.SharedKernel.Exceptions;

namespace ZyunSoft.Identity.Service.Features.User.Exceptions;

/// <summary>
/// Вказаний зовнішній провайдер уже підключений до користувача.
/// </summary>
public sealed class UserProviderAlreadyLinkedException : DomainException;
