using ZyunSoft.Identity.Service.Domain.Shared.Exceptions;

namespace ZyunSoft.Identity.Service.Domain.Project.Entities.Translation.Exceptions;

/// <summary>
/// Проєкт має містити принаймні один переклад.
/// </summary>
public sealed class ProjectTranslationRequiredException : DomainException;
