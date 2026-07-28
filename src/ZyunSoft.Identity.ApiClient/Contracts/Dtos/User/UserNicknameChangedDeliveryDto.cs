namespace ZyunSoft.Identity.ApiClient.Contracts.Dtos.User;

/// <summary>Подія про зміну нікнейма користувача.</summary>
/// <param name="DeliveryId">Ідентифікатор доставки для ідемпотентної обробки.</param>
/// <param name="UserId">Зовнішній UUID користувача.</param>
/// <param name="PreviousNickname">Нікнейм до зміни.</param>
/// <param name="Nickname">Новий нікнейм.</param>
/// <param name="Attempt">Номер спроби доставки.</param>
public sealed record UserNicknameChangedDeliveryDto(
	Guid DeliveryId,
	Guid UserId,
	string PreviousNickname,
	string Nickname,
	int Attempt);
