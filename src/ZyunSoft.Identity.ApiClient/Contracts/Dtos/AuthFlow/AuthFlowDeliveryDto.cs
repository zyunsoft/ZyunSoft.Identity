namespace ZyunSoft.Identity.ApiClient.Contracts.Dtos.AuthFlow;

/// <summary>
/// Одноразова подія про готовий до підтвердження auth flow.
/// </summary>
/// <param name="FlowId">Ідентифікатор auth flow.</param>
public sealed record AuthFlowDeliveryDto(Guid FlowId);
