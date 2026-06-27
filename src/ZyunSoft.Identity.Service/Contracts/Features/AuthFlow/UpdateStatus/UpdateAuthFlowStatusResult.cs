using ZyunSoft.Identity.Service.Domain.AuthFlow.Enums;

namespace ZyunSoft.Identity.Service.Contracts.Features.AuthFlow.UpdateStatus;

/// <summary>
/// Результат зміни статусу auth flow.
/// </summary>
/// <param name="AuthFlowId">Ідентифікатор auth flow.</param>
/// <param name="Status">Поточний статус auth flow.</param>
public sealed record UpdateAuthFlowStatusResult(
	Guid AuthFlowId,
	AuthFlowStatus Status);
