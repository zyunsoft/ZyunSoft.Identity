namespace ZyunSoft.Identity.ApiClient.Contracts.Dtos.AuthFlow;

/// <summary>Дані для одноразового відкриття auth flow у браузері.</summary>
/// <param name="FlowId">Ідентифікатор auth flow.</param>
/// <param name="Secret">Одноразовий секрет для прив'язки flow до браузера.</param>
public sealed record AuthFlowStartDto(Guid FlowId, string Secret);
