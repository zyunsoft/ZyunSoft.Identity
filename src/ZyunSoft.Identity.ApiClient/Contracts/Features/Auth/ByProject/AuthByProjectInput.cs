namespace ZyunSoft.Identity.ApiClient.Contracts.Features.Auth.ByProject;

/// <summary>
/// Вхідні дані для автентифікації проєкта.
/// </summary>
public sealed record AuthByProjectInput(Guid ProjectExternalId, string Secret);
