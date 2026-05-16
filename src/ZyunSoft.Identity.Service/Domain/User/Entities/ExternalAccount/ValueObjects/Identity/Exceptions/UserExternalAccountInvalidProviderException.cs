using ZyunSoft.Identity.Service.Domain.Shared.Exceptions;

namespace ZyunSoft.Identity.Service.Domain.User.Entities.ExternalAccount.ValueObjects.Identity.Exceptions;

/// <summary>
/// Виключення, що виникає, коли провайдер зовнішнього акаунта некоректний.
/// </summary>
public sealed class UserExternalAccountInvalidProviderException : DomainException;
