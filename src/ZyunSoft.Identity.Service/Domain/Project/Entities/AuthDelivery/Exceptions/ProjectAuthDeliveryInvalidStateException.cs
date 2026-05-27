using ZyunSoft.Identity.Service.Domain.Shared.Exceptions;

namespace ZyunSoft.Identity.Service.Domain.Project.Entities.AuthDelivery.Exceptions;

/// <summary>
/// Некоректний стан налаштувань доставки результатів авторизації.
/// </summary>
public sealed class ProjectAuthDeliveryInvalidStateException : DomainException;
