using ZyunSoft.Identity.Service.SharedKernel.Exceptions;

namespace ZyunSoft.Identity.Service.Features.Project.AuthDelivery.Exceptions;

/// <summary>
/// Некоректний стан налаштувань доставки результатів авторизації.
/// </summary>
public sealed class ProjectAuthDeliveryInvalidStateException : DomainException;
