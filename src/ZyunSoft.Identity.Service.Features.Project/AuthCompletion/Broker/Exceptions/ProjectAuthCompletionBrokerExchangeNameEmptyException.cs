using ZyunSoft.Identity.Service.SharedKernel.Exceptions;

namespace ZyunSoft.Identity.Service.Features.Project.AuthCompletion.Broker.Exceptions;

/// <summary>
/// Exchange name для доставки через брокер повідомлень порожній.
/// </summary>
public sealed class ProjectAuthCompletionBrokerExchangeNameEmptyException : DomainException;
