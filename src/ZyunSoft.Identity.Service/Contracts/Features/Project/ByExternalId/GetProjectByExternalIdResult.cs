using ZyunSoft.Identity.ApiClient.Contracts.Dtos.Project;

namespace ZyunSoft.Identity.Service.Contracts.Features.Project.ByExternalId;

/// <summary>
/// Результат отримання проєкта за зовнішнім UUID ідентифікатором.
/// </summary>
/// <param name="Project">Дані проєкта.</param>
public sealed record GetProjectByExternalIdResult(ProjectDto Project);
