using ZyunSoft.Identity.ApiClient.Contracts.Dtos.Project;
using ZyunSoft.Identity.Service.Domain.Project;
using ZyunSoft.Identity.Service.Domain.Shared.Enums;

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
	/// <param name="language">Мова текстових полів.</param>
	/// <returns>DTO проєкта.</returns>
	internal static ProjectDto ToDto(Project project, Language language)
	{
		ArgumentNullException.ThrowIfNull(project);

		return new ProjectDto(
			project.Id.Value,
			project.Data.ExternalId.Value,
			project.Data.OwnerId.Value,
			project.Data.GetName(language).Value,
			project.Data.GetDescription(language).Value,
			(long)project.Data.RequiredProviders.Value);
	}
}
