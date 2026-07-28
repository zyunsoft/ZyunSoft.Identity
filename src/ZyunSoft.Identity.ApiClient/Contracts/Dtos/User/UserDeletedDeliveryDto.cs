namespace ZyunSoft.Identity.ApiClient.Contracts.Dtos.User;

/// <summary>Подія про незворотне видалення облікового запису.</summary>
/// <param name="DeliveryId">Ідентифікатор доставки для ідемпотентної обробки.</param>
/// <param name="UserId">Зовнішній UUID видаленого користувача.</param>
/// <param name="Attempt">Номер спроби доставки.</param>
public sealed record UserDeletedDeliveryDto(Guid DeliveryId, Guid UserId, int Attempt);
