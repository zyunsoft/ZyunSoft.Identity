using ZyunSoft.Identity.Service.Domain.Project.ValueObjects.Description;
using ZyunSoft.Identity.Service.Domain.Project.ValueObjects.Name;
using ZyunSoft.Identity.Service.Domain.Shared.Enums;

namespace ZyunSoft.Identity.Service.Domain.Project.Entities.Translation;

/// <summary>
/// Локалізований текст проєкта.
/// </summary>
public sealed class ProjectTranslation
{
	/// <summary>
	/// Мова перекладу.
	/// </summary>
	public Language Language { get; }

	/// <summary>
	/// Локалізована назва проєкта.
	/// </summary>
	public ProjectName Name { get; private set; }

	/// <summary>
	/// Локалізований опис проєкта.
	/// </summary>
	public ProjectDescription Description { get; private set; }

	internal ProjectTranslation(
		Language language,
		ProjectName name,
		ProjectDescription description)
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
	public static ProjectTranslation Create(
		Language language,
		ProjectName name,
		ProjectDescription description)
	{
		return new ProjectTranslation(language, name, description);
	}

	/// <summary>
	/// Змінює локалізовану назву проєкта.
	/// </summary>
	public void Rename(ProjectName name)
	{
		ArgumentNullException.ThrowIfNull(name);
		Name = name;
	}

	/// <summary>
	/// Змінює локалізований опис проєкта.
	/// </summary>
	public void ChangeDescription(ProjectDescription description)
	{
		ArgumentNullException.ThrowIfNull(description);
		Description = description;
	}
}
