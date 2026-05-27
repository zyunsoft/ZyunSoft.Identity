namespace ZyunSoft.Identity.Service.Domain.Project.Entities.AuthDelivery.Enums;

/// <summary>
/// Тип доставки результатів авторизації для проєкта.
/// </summary>
public enum ProjectAuthDeliveryType : long
{
	/// <summary>
	/// Доставка вимкнена.
	/// </summary>
	Disabled = 0,

	/// <summary>
	/// Доставка через webhook.
	/// </summary>
	Webhook = 1,

	/// <summary>
	/// Доставка через брокер повідомлень.
	/// </summary>
	MessageBroker = 2,
}
