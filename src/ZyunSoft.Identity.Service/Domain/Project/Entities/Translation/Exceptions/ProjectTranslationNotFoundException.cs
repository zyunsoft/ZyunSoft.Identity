using ZyunSoft.Identity.Service.Domain.Shared.Enums;
using ZyunSoft.Identity.Service.Domain.Shared.Exceptions;

namespace ZyunSoft.Identity.Service.Domain.Project.Entities.Translation.Exceptions;

/// <summary>
/// Переклад проєкта для мови не знайдено.
/// </summary>
public sealed class ProjectTranslationNotFoundException(Language language) : DomainException
{
	/// <summary>
	/// Мова відсутнього перекладу.
	/// </summary>
	public Language Language { get; } = language;
}
