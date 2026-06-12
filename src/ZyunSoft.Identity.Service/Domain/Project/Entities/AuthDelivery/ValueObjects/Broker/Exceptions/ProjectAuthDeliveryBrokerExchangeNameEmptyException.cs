using ZyunSoft.Identity.Service.Domain.Shared.Exceptions;

namespace ZyunSoft.Identity.Service.Domain.Project.Entities.AuthDelivery.ValueObjects.Broker.Exceptions;

/// <summary>
/// Exchange name для доставки через брокер повідомлень порожній.
/// </summary>
public sealed class ProjectAuthDeliveryBrokerExchangeNameEmptyException : DomainException;
