using ZyunSoft.Identity.Service.Domain.Project.Entities.AuthDelivery.ValueObjects.Broker.Exceptions;

namespace ZyunSoft.Identity.Service.Domain.Project.Entities.AuthDelivery.ValueObjects.Broker;

/// <summary>
/// Налаштування доставки через брокер повідомлень.
/// </summary>
public sealed record ProjectAuthDeliveryBrokerVO
{
	/// <summary>
	/// Назва exchange для доставки.
	/// </summary>
	public string ExchangeName { get; }

	/// <summary>
	/// Додатковий маршрут або ключ маршрутизації.
	/// </summary>
	public string? RoutingKey { get; }

	/// <summary>
	/// Створює налаштування доставки через брокер повідомлень.
	/// </summary>
	/// <param name="exchangeName">Назва exchange.</param>
	/// <param name="routingKey">Додатковий ключ маршрутизації.</param>
	/// <exception cref="ProjectAuthDeliveryBrokerExchangeNameEmptyException">Виникає, коли exchange name порожній.</exception>
	public ProjectAuthDeliveryBrokerVO(string exchangeName, string? routingKey = null)
	{
		if (string.IsNullOrWhiteSpace(exchangeName))
		{
			throw new ProjectAuthDeliveryBrokerExchangeNameEmptyException();
		}

		ExchangeName = exchangeName.Trim();
		RoutingKey = string.IsNullOrWhiteSpace(routingKey) ? null : routingKey.Trim();
	}

	/// <summary>
	/// Повертає рядкове представлення налаштування брокера.
	/// </summary>
	public override string ToString()
	{
		return string.IsNullOrWhiteSpace(RoutingKey)
			? ExchangeName
			: $"{ExchangeName}:{RoutingKey}";
	}
}
