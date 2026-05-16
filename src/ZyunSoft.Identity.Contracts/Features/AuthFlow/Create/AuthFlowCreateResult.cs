namespace ZyunSoft.Identity.Contracts.Features.AuthFlow.Create;

/// <summary>
/// Результат створення auth flow.
/// </summary>
/// <param name="AuthFlowId">Ідентифікатор створеного auth flow.</param>
public sealed record AuthFlowCreateResult(Guid AuthFlowId);
