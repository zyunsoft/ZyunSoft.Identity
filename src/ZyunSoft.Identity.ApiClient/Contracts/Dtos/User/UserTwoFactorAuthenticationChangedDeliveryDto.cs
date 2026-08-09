namespace ZyunSoft.Identity.ApiClient.Contracts.Dtos.User;

/// <summary>Подія про зміну стану двоетапної перевірки користувача.</summary>
/// <param name="DeliveryId">Ідентифікатор доставки.</param>
/// <param name="UserId">Зовнішній UUID користувача.</param>
/// <param name="Enabled">Новий стан 2FA.</param>
/// <param name="Attempt">Номер спроби доставки.</param>
public sealed record UserTwoFactorAuthenticationChangedDeliveryDto(
	Guid DeliveryId,
	Guid UserId,
	bool Enabled,
	int Attempt);
