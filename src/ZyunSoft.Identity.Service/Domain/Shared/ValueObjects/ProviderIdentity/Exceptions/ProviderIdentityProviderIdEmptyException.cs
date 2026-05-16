using ZyunSoft.Identity.Service.Domain.Shared.Exceptions;

namespace ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.ProviderIdentity.Exceptions;

/// <summary>
/// Виняток для порожнього providerId.
/// </summary>
public sealed class ProviderIdentityProviderIdEmptyException : DomainException;
