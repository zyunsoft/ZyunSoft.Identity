using ZyunSoft.Identity.Service.Features.Project.Description;
using ZyunSoft.Identity.Service.Features.Project.Name;

namespace ZyunSoft.Identity.Service.Features.Project.Translation.Persistence;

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
