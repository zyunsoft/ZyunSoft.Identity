using ZyunSoft.Identity.Service.Domain.Shared.Exceptions;

namespace ZyunSoft.Identity.Service.Domain.Project.ValueObjects.ProjectName.Exceptions;

/// <summary>
/// Назва проєкта не може бути порожньою або містити лише пробіли.
/// </summary>
public sealed class ProjectNameEmptyException : DomainException;
