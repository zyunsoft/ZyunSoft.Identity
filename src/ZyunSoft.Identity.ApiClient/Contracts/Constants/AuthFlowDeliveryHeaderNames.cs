namespace ZyunSoft.Identity.ApiClient.Contracts.Constants;

/// <summary>Назви HTTP-заголовків доставки підтвердженого auth flow.</summary>
public static class AuthFlowDeliveryHeaderNames
{
	/// <summary>Стабільний ідентифікатор доставки для дедуплікації.</summary>
	public const string DeliveryId = ProjectDeliveryHeaderNames.DeliveryId;

	/// <summary>Порядковий номер спроби доставки.</summary>
	public const string Attempt = ProjectDeliveryHeaderNames.Attempt;

	/// <summary>HMAC SHA-256 підпис незміненого тіла повідомлення.</summary>
	public const string Signature = ProjectDeliveryHeaderNames.Signature;
}
