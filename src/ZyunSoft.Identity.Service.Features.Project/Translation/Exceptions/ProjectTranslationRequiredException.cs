using ZyunSoft.Identity.Service.SharedKernel.Exceptions;

namespace ZyunSoft.Identity.Service.Features.Project.Translation.Exceptions;

/// <summary>
/// Проєкт має містити принаймні один переклад.
/// </summary>
public sealed class ProjectTranslationRequiredException : DomainException;
