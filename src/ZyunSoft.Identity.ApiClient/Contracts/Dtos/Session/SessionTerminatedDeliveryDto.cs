namespace ZyunSoft.Identity.ApiClient.Contracts.Dtos.Session;

/// <summary>Подія про завершення сесії у проєкті.</summary>
/// <param name="DeliveryId">Стабільний ідентифікатор доставки для дедуплікації.</param>
/// <param name="SessionId">Ідентифікатор завершеної сесії.</param>
/// <param name="Attempt">Порядковий номер спроби доставки.</param>
public sealed record SessionTerminatedDeliveryDto(Guid DeliveryId, Guid SessionId, int Attempt);
