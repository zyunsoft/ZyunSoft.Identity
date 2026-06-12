using ZyunSoft.Identity.Service.Domain.Project.Entities.Translation;
using ZyunSoft.Identity.Service.Domain.Project.ValueObjects.Description;
using ZyunSoft.Identity.Service.Domain.Project.ValueObjects.Name;
using ZyunSoft.Identity.Service.Infrastructure.Persistence.Tables.Projects.Models;

namespace ZyunSoft.Identity.Service.Infrastructure.Persistence.Tables.Projects.Mapping;

/// <summary>
/// Мапер перекладів проєкта.
/// </summary>
internal static class ProjectTranslationMapper
{
	/// <summary>
	/// Перетворює persistence-модель у доменний переклад.
	/// </summary>
	/// <param name="model">Модель перекладу з БД.</param>
	/// <returns>Доменний переклад.</returns>
	internal static ProjectTranslationEntity ToDomain(ProjectTranslationModel model)
	{
		ArgumentNullException.ThrowIfNull(model);

		return ProjectTranslationEntity.Create(
			model.Language,
			new ProjectNameVO(model.Name),
			new ProjectDescriptionVO(model.Description));
	}

	/// <summary>
	/// Перетворює доменний переклад у persistence-модель.
	/// </summary>
	/// <param name="translation">Доменний переклад.</param>
	/// <returns>Модель для БД.</returns>
	internal static ProjectTranslationModel ToModel(ProjectTranslationEntity translation)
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
