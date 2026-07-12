using ZyunSoft.Identity.Service.SharedKernel.Enums;
using ZyunSoft.Identity.Service.SharedKernel.Exceptions;

namespace ZyunSoft.Identity.Service.Features.Project.Translation.Exceptions;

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
