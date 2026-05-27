using ZyunSoft.Identity.Service.Domain.Shared.Exceptions;

namespace ZyunSoft.Identity.Service.Domain.Project.Entities.AuthDelivery.ValueObjects.Broker.Exceptions;

/// <summary>
/// Ціль для доставки через брокер повідомлень порожня.
/// </summary>
public sealed class ProjectAuthDeliveryBrokerTargetEmptyException : DomainException;
