using ZyunSoft.Identity.Service.SharedKernel.Exceptions;

namespace ZyunSoft.Identity.Service.Features.Project.AuthDelivery.Broker.Exceptions;

/// <summary>
/// Exchange name для доставки через брокер повідомлень порожній.
/// </summary>
public sealed class ProjectAuthDeliveryBrokerExchangeNameEmptyException : DomainException;
