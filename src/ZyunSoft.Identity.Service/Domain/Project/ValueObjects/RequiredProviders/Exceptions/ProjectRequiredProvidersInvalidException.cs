using ZyunSoft.Identity.Service.Domain.Shared.Exceptions;

namespace ZyunSoft.Identity.Service.Domain.Project.ValueObjects.RequiredProviders.Exceptions;

/// <summary>
/// Маска обов'язкових провайдерів містить невідомі значення.
/// </summary>
public sealed class ProjectRequiredProvidersInvalidException : DomainException;
