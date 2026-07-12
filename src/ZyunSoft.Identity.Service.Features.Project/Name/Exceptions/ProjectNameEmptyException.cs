using ZyunSoft.Identity.Service.SharedKernel.Exceptions;

namespace ZyunSoft.Identity.Service.Features.Project.Name.Exceptions;

/// <summary>
/// Назва проєкта не може бути порожньою або містити лише пробіли.
/// </summary>
public sealed class ProjectNameEmptyException : DomainException;
