using ZyunSoft.Identity.Service.Domain.AuthFlow.Enums;

namespace ZyunSoft.Identity.Service.Contracts.Features.AuthFlow.UpdateStatus;

/// <summary>
/// Вхідні дані для зміни статусу auth flow.
/// </summary>
/// <param name="AuthFlowId">Ідентифікатор auth flow.</param>
/// <param name="Status">Новий статус auth flow.</param>
public sealed record UpdateAuthFlowStatusInput(
	Guid AuthFlowId,
	AuthFlowStatus Status);
