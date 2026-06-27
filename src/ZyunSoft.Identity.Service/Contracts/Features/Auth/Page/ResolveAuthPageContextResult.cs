using ZyunSoft.Identity.ApiClient.Contracts.Dtos.Project;
using ZyunSoft.Identity.Service.Domain.AuthFlow.Enums;

namespace ZyunSoft.Identity.Service.Contracts.Features.Auth.Page;

/// <summary>
/// Результат резолву контексту auth-сторінки.
/// </summary>
/// <param name="Project">Проєкт для відображення.</param>
/// <param name="AuthFlowId">Ідентифікатор auth flow, якщо його вдалося визначити.</param>
/// <param name="AuthFlowType">Тип auth flow, якщо він відомий.</param>
/// <param name="AuthFlowStatus">Статус auth flow, якщо його вдалося визначити.</param>
/// <param name="Nickname">Nickname з auth flow, якщо він є.</param>
/// <param name="IsAuthFlowMissing">Ознака, що flow не знайдено і не було створено нового.</param>
public sealed record ResolveAuthPageContextResult(
	ProjectDto Project,
	Guid? AuthFlowId,
	AuthFlowType? AuthFlowType,
	AuthFlowStatus? AuthFlowStatus,
	string? Nickname,
	bool IsAuthFlowMissing);
