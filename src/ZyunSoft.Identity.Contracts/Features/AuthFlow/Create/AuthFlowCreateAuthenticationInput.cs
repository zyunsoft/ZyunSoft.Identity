namespace ZyunSoft.Identity.Contracts.Features.AuthFlow.Create;

/// <summary>
/// Вхідні дані для створення auth flow аутентифікації.
/// </summary>
/// <param name="ProjectId">Ідентифікатор проєкта.</param>
/// <param name="IpAddress">IP-адреса клієнта.</param>
public sealed record AuthFlowCreateAuthenticationInput(long ProjectId, string IpAddress);
