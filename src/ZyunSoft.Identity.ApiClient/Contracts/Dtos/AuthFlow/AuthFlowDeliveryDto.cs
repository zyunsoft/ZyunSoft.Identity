namespace ZyunSoft.Identity.ApiClient.Contracts.Dtos.AuthFlow;

/// <summary>
/// Подія про auth flow, готовий до підтвердження стороннім проєктом.
/// </summary>
/// <param name="DeliveryId">Стабільний ідентифікатор доставки для дедуплікації отримувачем.</param>
/// <param name="FlowId">Ідентифікатор auth flow.</param>
/// <param name="State">Непрозоре значення, передане проєктом під час створення flow.</param>
/// <param name="Attempt">Порядковий номер спроби доставки, починаючи з <c>1</c>.</param>
public sealed record AuthFlowDeliveryDto(Guid DeliveryId, Guid FlowId, string? State, int Attempt);
