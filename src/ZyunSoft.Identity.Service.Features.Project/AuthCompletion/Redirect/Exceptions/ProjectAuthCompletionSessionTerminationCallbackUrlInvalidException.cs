using ZyunSoft.Identity.Service.SharedKernel.Exceptions;

namespace ZyunSoft.Identity.Service.Features.Project.AuthCompletion.Redirect.Exceptions;

/// <summary>
/// Callback URL для сповіщення про завершення сесії некоректний.
/// </summary>
public sealed class ProjectAuthCompletionSessionTerminationCallbackUrlInvalidException : DomainException;
