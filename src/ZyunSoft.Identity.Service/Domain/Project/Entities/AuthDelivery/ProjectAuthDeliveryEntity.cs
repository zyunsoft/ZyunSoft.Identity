using ZyunSoft.Identity.Service.Domain.Project.Entities.AuthDelivery.Enums;
using ZyunSoft.Identity.Service.Domain.Project.Entities.AuthDelivery.Exceptions;
using ZyunSoft.Identity.Service.Domain.Project.Entities.AuthDelivery.ValueObjects.Broker;
using ZyunSoft.Identity.Service.Domain.Project.Entities.AuthDelivery.ValueObjects.Webhook;

namespace ZyunSoft.Identity.Service.Domain.Project.Entities.AuthDelivery;

/// <summary>
/// Налаштування доставки результатів авторизації для проєкта.
/// </summary>
public sealed class ProjectAuthDeliveryEntity
{
	/// <summary>
	/// Тип доставки.
	/// </summary>
	public ProjectAuthDeliveryType Type { get; private set; }

	/// <summary>
	/// Налаштування webhook, якщо обрано відповідний тип доставки.
	/// </summary>
	public ProjectAuthDeliveryWebhookVO? Webhook { get; private set; }

	/// <summary>
	/// Налаштування брокера повідомлень, якщо обрано відповідний тип доставки.
	/// </summary>
	public ProjectAuthDeliveryBrokerVO? Broker { get; private set; }

	private ProjectAuthDeliveryEntity(
		ProjectAuthDeliveryType type,
		ProjectAuthDeliveryWebhookVO? webhook = null,
		ProjectAuthDeliveryBrokerVO? broker = null)
	{
		Type = type;
		Webhook = webhook;
		Broker = broker;

		ValidateState();
	}

	/// <summary>
	/// Створює конфігурацію без доставки.
	/// </summary>
	public static ProjectAuthDeliveryEntity CreateDisabled()
	{
		return new ProjectAuthDeliveryEntity(ProjectAuthDeliveryType.Disabled);
	}

	/// <summary>
	/// Створює конфігурацію доставки через webhook.
	/// </summary>
	public static ProjectAuthDeliveryEntity CreateWebhook(ProjectAuthDeliveryWebhookVO webhook)
	{
		ArgumentNullException.ThrowIfNull(webhook);

		return new ProjectAuthDeliveryEntity(ProjectAuthDeliveryType.Webhook, webhook);
	}

	/// <summary>
	/// Створює конфігурацію доставки через брокер повідомлень.
	/// </summary>
	public static ProjectAuthDeliveryEntity CreateBroker(ProjectAuthDeliveryBrokerVO broker)
	{
		ArgumentNullException.ThrowIfNull(broker);

		return new ProjectAuthDeliveryEntity(ProjectAuthDeliveryType.MessageBroker, broker: broker);
	}

	/// <summary>
	/// Налаштовує доставку через webhook.
	/// </summary>
	/// <param name="webhook">Webhook-налаштування.</param>
	public void ConfigureWebhook(ProjectAuthDeliveryWebhookVO webhook)
	{
		ArgumentNullException.ThrowIfNull(webhook);

		Type = ProjectAuthDeliveryType.Webhook;
		Webhook = webhook;
		Broker = null;
		ValidateState();
	}

	/// <summary>
	/// Налаштовує доставку через брокер повідомлень.
	/// </summary>
	/// <param name="broker">Налаштування брокера повідомлень.</param>
	public void ConfigureBroker(ProjectAuthDeliveryBrokerVO broker)
	{
		ArgumentNullException.ThrowIfNull(broker);

		Type = ProjectAuthDeliveryType.MessageBroker;
		Broker = broker;
		Webhook = null;
		ValidateState();
	}

	/// <summary>
	/// Вимикає доставку результатів авторизації.
	/// </summary>
	public void Disable()
	{
		Type = ProjectAuthDeliveryType.Disabled;
		Webhook = null;
		Broker = null;
	}

	private void ValidateState()
	{
		var isValid = Type switch
		{
			ProjectAuthDeliveryType.Disabled => Webhook is null && Broker is null,
			ProjectAuthDeliveryType.Webhook => Webhook is not null && Broker is null,
			ProjectAuthDeliveryType.MessageBroker => Webhook is null && Broker is not null,
			_ => false
		};

		if (!isValid)
		{
			throw new ProjectAuthDeliveryInvalidStateException();
		}
	}
}
