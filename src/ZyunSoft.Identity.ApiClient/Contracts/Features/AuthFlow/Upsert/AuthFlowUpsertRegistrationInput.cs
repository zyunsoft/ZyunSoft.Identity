namespace ZyunSoft.Identity.ApiClient.Contracts.Features.AuthFlow.Upsert;

/// <summary>
/// Вхідні дані для upsert auth flow реєстрації.
/// </summary>
/// <param name="ProjectId">Ідентифікатор проєкта.</param>
/// <param name="IpAddress">IP-адреса клієнта.</param>
/// <param name="Nickname">Нікнейм користувача.</param>
public sealed record AuthFlowUpsertRegistrationInput(long ProjectId, string IpAddress, string Nickname);
