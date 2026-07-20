using ZyunSoft.Identity.Service.SharedKernel.Exceptions;

namespace ZyunSoft.Identity.Service.Features.Project.Exceptions;

/// <summary>Виникає, коли переданий секрет не належить проєкту.</summary>
public sealed class ProjectSecretInvalidException : DomainException;
