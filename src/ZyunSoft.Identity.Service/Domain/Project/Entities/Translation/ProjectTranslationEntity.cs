using ZyunSoft.Identity.Service.Domain.Project.ValueObjects.Description;
using ZyunSoft.Identity.Service.Domain.Project.ValueObjects.Name;
using ZyunSoft.Identity.Service.Domain.Shared.Enums;

namespace ZyunSoft.Identity.Service.Domain.Project.Entities.Translation;

/// <summary>
/// Локалізований текст проєкта.
/// </summary>
public sealed class ProjectTranslationEntity
{
	/// <summary>
	/// Мова перекладу.
	/// </summary>
	public Language Language { get; }

	/// <summary>
	/// Локалізована назва проєкта.
	/// </summary>
	public ProjectNameVO Name { get; private set; }

	/// <summary>
	/// Локалізований опис проєкта.
	/// </summary>
	public ProjectDescriptionVO Description { get; private set; }

	internal ProjectTranslationEntity(
		Language language,
		ProjectNameVO name,
		ProjectDescriptionVO description)
	{
		ArgumentNullException.ThrowIfNull(name);
		ArgumentNullException.ThrowIfNull(description);

		Language = language;
		Name = name;
		Description = description;
	}

	/// <summary>
	/// Створює переклад проєкта.
	/// </summary>
	public static ProjectTranslationEntity Create(
		Language language,
		ProjectNameVO name,
		ProjectDescriptionVO description)
	{
		return new ProjectTranslationEntity(language, name, description);
	}

	/// <summary>
	/// Змінює локалізовану назву проєкта.
	/// </summary>
	public void Rename(ProjectNameVO name)
	{
		ArgumentNullException.ThrowIfNull(name);
		Name = name;
	}

	/// <summary>
	/// Змінює локалізований опис проєкта.
	/// </summary>
	public void ChangeDescription(ProjectDescriptionVO description)
	{
		ArgumentNullException.ThrowIfNull(description);
		Description = description;
	}
}
