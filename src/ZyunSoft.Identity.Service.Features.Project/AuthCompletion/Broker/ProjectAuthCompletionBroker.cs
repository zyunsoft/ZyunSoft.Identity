using ZyunSoft.Identity.Service.Features.Project.AuthCompletion.Broker.Exceptions;

namespace ZyunSoft.Identity.Service.Features.Project.AuthCompletion.Broker;

/// <summary>
/// Налаштування доставки через брокер повідомлень.
/// </summary>
public sealed record ProjectAuthCompletionBroker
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
	/// <exception cref="ProjectAuthCompletionBrokerExchangeNameEmptyException">Виникає, коли exchange name порожній.</exception>
	public ProjectAuthCompletionBroker(string exchangeName, string? routingKey = null)
	{
		if (string.IsNullOrWhiteSpace(exchangeName))
		{
			throw new ProjectAuthCompletionBrokerExchangeNameEmptyException();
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
