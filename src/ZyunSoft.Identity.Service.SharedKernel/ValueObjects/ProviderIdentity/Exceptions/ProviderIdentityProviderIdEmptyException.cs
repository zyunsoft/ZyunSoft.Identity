using ZyunSoft.Identity.Service.SharedKernel.Exceptions;

namespace ZyunSoft.Identity.Service.SharedKernel.ValueObjects.ProviderIdentity.Exceptions;

/// <summary>
/// Виняток для порожнього providerId.
/// </summary>
public sealed class ProviderIdentityProviderIdEmptyException : DomainException;
