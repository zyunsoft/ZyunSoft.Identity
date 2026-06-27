using ZyunSoft.Identity.ApiClient.Contracts.Dtos.Project;

namespace ZyunSoft.Identity.Service.Contracts.Features.Project.ById;

/// <summary>
/// Результат отримання проєкта за внутрішнім ідентифікатором.
/// </summary>
/// <param name="Project">Дані проєкта.</param>
public sealed record GetProjectByIdResult(ProjectDto Project);
