using ZyunSoft.Identity.ApiClient.Contracts.Dtos.Project;
using ZyunSoft.Identity.Service.Domain.Project;

namespace ZyunSoft.Identity.Service.Application.Mapping;

/// <summary>
/// Мапер проєктів у DTO.
/// </summary>
internal static class ProjectMapper
{
	/// <summary>
	/// Перетворює доменний проєкт у DTO.
	/// </summary>
	/// <param name="project">Доменний агрегат проєкта.</param>
	/// <returns>DTO проєкта.</returns>
	internal static ProjectDto ToDto(ProjectAggregate project)
	{
		ArgumentNullException.ThrowIfNull(project);

		return new ProjectDto(
			project.Id.Value,
			project.ExternalId.Value,
			project.OwnerId.Value,
			project.Name.Value,
			(long)project.RequiredProviders.Value);
	}
}
