using ZyunSoft.Identity.Service.SharedKernel.Enums;
using ZyunSoft.Identity.Service.SharedKernel.Exceptions;

namespace ZyunSoft.Identity.Service.Features.Project.Translation.Exceptions;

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
