namespace ZyunSoft.Identity.Contracts.Features.AuthFlow.Create;

/// <summary>
/// Вхідні дані для створення auth flow реєстрації.
/// </summary>
/// <param name="ProjectId">Ідентифікатор проєкта.</param>
/// <param name="IpAddress">IP-адреса клієнта.</param>
/// <param name="Nickname">Нікнейм користувача.</param>
public sealed record AuthFlowCreateRegistrationInput(long ProjectId, string IpAddress, string Nickname);
