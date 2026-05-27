namespace ZyunSoft.Identity.ApiClient.Contracts.Features.AuthFlow.Upsert;

/// <summary>
/// Вхідні дані для upsert auth flow аутентифікації.
/// </summary>
/// <param name="ProjectId">Ідентифікатор проєкта.</param>
/// <param name="IpAddress">IP-адреса клієнта.</param>
public sealed record AuthFlowUpsertAuthenticationInput(long ProjectId, string IpAddress);
