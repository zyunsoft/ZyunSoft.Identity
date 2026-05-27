using ZyunSoft.Identity.Service.Domain.Project.Entities.AuthDelivery.ValueObjects.Broker.Exceptions;

namespace ZyunSoft.Identity.Service.Domain.Project.Entities.AuthDelivery.ValueObjects.Broker;

/// <summary>
/// Налаштування доставки через брокер повідомлень.
/// </summary>
public sealed record ProjectAuthDeliveryBrokerVO
{
	/// <summary>
	/// Логічна ціль доставки, наприклад черга або routing key.
	/// </summary>
	public string Target { get; }

	/// <summary>
	/// Додатковий маршрут або ключ маршрутизації.
	/// </summary>
	public string? RoutingKey { get; }

	/// <summary>
	/// Створює налаштування доставки через брокер повідомлень.
	/// </summary>
	/// <param name="target">Логічна ціль доставки.</param>
	/// <param name="routingKey">Додатковий ключ маршрутизації.</param>
	/// <exception cref="ProjectAuthDeliveryBrokerTargetEmptyException">Виникає, коли ціль порожня.</exception>
	public ProjectAuthDeliveryBrokerVO(string target, string? routingKey = null)
	{
		if (string.IsNullOrWhiteSpace(target))
		{
			throw new ProjectAuthDeliveryBrokerTargetEmptyException();
		}

		Target = target.Trim();
		RoutingKey = string.IsNullOrWhiteSpace(routingKey) ? null : routingKey.Trim();
	}

	/// <summary>
	/// Повертає рядкове представлення налаштування брокера.
	/// </summary>
	public override string ToString()
	{
		return string.IsNullOrWhiteSpace(RoutingKey)
			? Target
			: $"{Target}:{RoutingKey}";
	}
}
