using ZyunSoft.Identity.Contracts.Dtos.Project;

namespace ZyunSoft.Identity.Contracts.Features.Auth.ByProject;

/// <summary>
/// Результат автентифікації проєкта.
/// </summary>
public sealed record AuthByProjectResult(
	bool IsAuthenticated,
	ProjectDto? Project = null);
