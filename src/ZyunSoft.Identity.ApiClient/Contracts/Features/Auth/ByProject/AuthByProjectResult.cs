using ZyunSoft.Identity.ApiClient.Contracts.Dtos.Project;

namespace ZyunSoft.Identity.ApiClient.Contracts.Features.Auth.ByProject;

/// <summary>
/// Результат автентифікації проєкта.
/// </summary>
public sealed record AuthByProjectResult(
	bool IsAuthenticated,
	ProjectDto? Project = null);
