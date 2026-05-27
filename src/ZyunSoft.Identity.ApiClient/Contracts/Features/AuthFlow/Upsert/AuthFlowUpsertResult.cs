namespace ZyunSoft.Identity.ApiClient.Contracts.Features.AuthFlow.Upsert;

/// <summary>
/// Результат upsert auth flow.
/// </summary>
/// <param name="AuthFlowId">Ідентифікатор auth flow.</param>
public sealed record AuthFlowUpsertResult(Guid AuthFlowId);
