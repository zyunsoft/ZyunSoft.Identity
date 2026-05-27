using ZyunSoft.Identity.Service.Domain.Shared.Enums;
using ZyunSoft.Identity.Service.Domain.Shared.Exceptions;

namespace ZyunSoft.Identity.Service.Domain.Project.Entities.Translation.Exceptions;

/// <summary>
/// Переклад проєкта для мови вже існує.
/// </summary>
public sealed class ProjectTranslationDuplicateException(Language language) : DomainException
{
	/// <summary>
	/// Мова дубльованого перекладу.
	/// </summary>
	public Language Language { get; } = language;
}
