using ZyunSoft.Identity.Service.Domain.Shared.Exceptions;

namespace ZyunSoft.Identity.Service.Domain.User.Entities.ExternalAccount.ValueObjects.Identity.Exceptions;

/// <summary>
/// Виключення, що виникає, коли ідентифікатор зовнішнього акаунта порожній.
/// </summary>
public sealed class UserExternalAccountProviderIdEmptyException : DomainException;
