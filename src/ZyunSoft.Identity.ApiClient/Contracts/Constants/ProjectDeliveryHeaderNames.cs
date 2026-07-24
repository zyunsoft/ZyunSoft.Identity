namespace ZyunSoft.Identity.ApiClient.Contracts.Constants;

/// <summary>Назви HTTP-заголовків інтеграційної доставки проєкту.</summary>
public static class ProjectDeliveryHeaderNames
{
	/// <summary>Тип інтеграційної події.</summary>
	public const string EventType = "X-Zyun-Identity-Event-Type";

	/// <summary>Стабільний ідентифікатор доставки для дедуплікації.</summary>
	public const string DeliveryId = "X-Zyun-Identity-Delivery-Id";

	/// <summary>Порядковий номер спроби доставки.</summary>
	public const string Attempt = "X-Zyun-Identity-Delivery-Attempt";

	/// <summary>HMAC SHA-256 підпис незміненого тіла повідомлення.</summary>
	public const string Signature = "X-Zyun-Identity-Signature";
}
