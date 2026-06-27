using ZyunSoft.Identity.Service.Domain.Project.Entities.Translation;
using ZyunSoft.Identity.Service.Domain.Project.ValueObjects.Description;
using ZyunSoft.Identity.Service.Domain.Project.ValueObjects.Name;

namespace ZyunSoft.Identity.Service.Infrastructure.Persistence.Projects.Stores.Translation;

/// <summary>
/// Мапер перекладів проєкта.
/// </summary>
internal static class ProjectTranslationMapper
{
	internal static ProjectTranslation ToDomain(ProjectTranslationModel model)
	{
		ArgumentNullException.ThrowIfNull(model);

		return ProjectTranslation.Create(
			model.Language,
			new ProjectName(model.Name),
			new ProjectDescription(model.Description));
	}

	internal static ProjectTranslationModel ToModel(ProjectTranslation translation)
	{
		ArgumentNullException.ThrowIfNull(translation);

		return new ProjectTranslationModel
		{
			Language = translation.Language,
			Name = translation.Name.Value,
			Description = translation.Description.Value
		};
	}
}
